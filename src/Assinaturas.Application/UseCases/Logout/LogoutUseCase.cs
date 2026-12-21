using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.Logout;

public sealed class LogoutUseCase
{
    private readonly ISessaoAuthRepository _sessaoRepository;

    public LogoutUseCase(ISessaoAuthRepository sessaoRepository)
    {
        _sessaoRepository = sessaoRepository;
    }

    public async Task ExecutarAsync(string sessaoId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(sessaoId, out var id))
            return;

        var sessao = await _sessaoRepository.ObterPorIdAsync(id, cancellationToken);
        if (sessao is null || sessao.RevogadaEmUtc is not null)
            return;

        sessao.Revogar(DateTime.UtcNow);
        await _sessaoRepository.AtualizarAsync(sessao, cancellationToken);
    }
}
