using Assinaturas.Application.Common.Messaging;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.RegistrarUsuario;

public sealed record RegistrarUsuarioCommand(string Nome, string Email);

public sealed record RegistrarUsuarioResult(Guid UsuarioId, Guid ClienteId, string Email);

/// <summary>
/// Cria a conta do cliente: registro de Cliente + Usuario com role Customer.
/// Se o e-mail já existir como Cliente (criado pelo admin), reutiliza o registro.
/// </summary>
public sealed class RegistrarUsuarioUseCase
{
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly IOutboxStore _outboxStore;

    public RegistrarUsuarioUseCase(
        IUsuarioRepository usuarioRepository,
        IClienteRepository clienteRepository,
        IOutboxStore outboxStore)
    {
        _usuarioRepository = usuarioRepository;
        _clienteRepository = clienteRepository;
        _outboxStore = outboxStore;
    }

    public async Task<RegistrarUsuarioResult> ExecutarAsync(
        RegistrarUsuarioCommand command,
        CancellationToken cancellationToken = default)
    {
        var email = command.Email?.Trim().ToLowerInvariant();
        var nome = command.Nome?.Trim();

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new ArgumentException("E-mail inválido.");
        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("Nome é obrigatório.");

        var existente = await _usuarioRepository.ObterPorEmailAsync(email, cancellationToken);
        if (existente is not null)
            throw new InvalidOperationException("Já existe uma conta com este e-mail.");

        var agora = DateTime.UtcNow;

        var cliente = await _clienteRepository.ObterPorEmailAsync(email, cancellationToken);
        if (cliente is null)
        {
            cliente = new Cliente(Guid.NewGuid(), nome, email, null, agora);
            await _clienteRepository.AdicionarAsync(cliente, cancellationToken);
        }

        var usuario = new Usuario(
            Guid.NewGuid(),
            email,
            nome,
            RoleUsuario.Customer,
            cliente.Id,
            agora);

        await _usuarioRepository.AdicionarAsync(usuario, cancellationToken);
        await _outboxStore.SalvarAlteracoesAsync(cancellationToken);

        return new RegistrarUsuarioResult(usuario.Id, cliente.Id, usuario.Email);
    }
}
