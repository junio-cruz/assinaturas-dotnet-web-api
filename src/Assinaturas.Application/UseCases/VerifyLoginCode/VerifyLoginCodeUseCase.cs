using Assinaturas.Application.Common.Auth;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.VerifyLoginCode;

public sealed record VerifyLoginCodeCommand(string Email, string Codigo);

public sealed record VerifyLoginCodeResult(
    string Token,
    string TokenType,
    DateTime ExpiraEmUtc,
    string Email,
    string Role,
    Guid? ClienteId);

public sealed class VerifyLoginCodeUseCase
{
    private static readonly TimeSpan DuracaoSessao = TimeSpan.FromDays(7);

    private readonly IDesafioLoginRepository _desafioRepository;
    private readonly ISessaoAuthRepository _sessaoRepository;
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly ISessaoTokenService _tokenService;

    public VerifyLoginCodeUseCase(
        IDesafioLoginRepository desafioRepository,
        ISessaoAuthRepository sessaoRepository,
        IUsuarioRepository usuarioRepository,
        ISessaoTokenService tokenService)
    {
        _desafioRepository = desafioRepository;
        _sessaoRepository = sessaoRepository;
        _usuarioRepository = usuarioRepository;
        _tokenService = tokenService;
    }

    public async Task<VerifyLoginCodeResult> ExecutarAsync(
        VerifyLoginCodeCommand command,
        CancellationToken cancellationToken = default)
    {
        var email = command.Email?.Trim().ToLowerInvariant();
        var codigo = command.Codigo?.Trim();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(codigo))
            throw new ArgumentException("E-mail e código são obrigatórios.");

        var agora = DateTime.UtcNow;
        var desafio = await _desafioRepository.ObterAtivoMaisRecenteAsync(email, cancellationToken);

        if (desafio is null || !desafio.EstaAtivo(agora))
            throw new CodigoLoginInvalidoException("Código expirado ou inexistente. Solicite um novo código.");

        if (desafio.EsgotouTentativas)
        {
            desafio.Revogar(agora);
            await _desafioRepository.AtualizarAsync(desafio, cancellationToken);
            throw new CodigoLoginInvalidoException("Número máximo de tentativas excedido. Solicite um novo código.");
        }

        if (!string.Equals(
                desafio.CodigoHash,
                CodigoLoginHasher.Hash(email, codigo),
                StringComparison.OrdinalIgnoreCase))
        {
            desafio.RegistrarTentativa();
            if (desafio.EsgotouTentativas)
                desafio.Revogar(agora);
            await _desafioRepository.AtualizarAsync(desafio, cancellationToken);
            throw new CodigoLoginInvalidoException("Código inválido.");
        }

        desafio.MarcarComoUsado(agora);
        await _desafioRepository.AtualizarAsync(desafio, cancellationToken);

        var usuario = await _usuarioRepository.ObterPorEmailAsync(email, cancellationToken)
            ?? throw new CodigoLoginInvalidoException("Nenhuma conta encontrada para este e-mail. Crie uma conta primeiro.");

        var sessao = new SessaoAuth(
            Guid.NewGuid(),
            email,
            agora,
            agora.Add(DuracaoSessao));

        await _sessaoRepository.AdicionarAsync(sessao, cancellationToken);

        var token = _tokenService.GerarToken(sessao, usuario);

        return new VerifyLoginCodeResult(
            token.Token,
            "Bearer",
            token.ExpiraEmUtc,
            sessao.Email,
            usuario.Role.ToString(),
            usuario.ClienteId);
    }
}
