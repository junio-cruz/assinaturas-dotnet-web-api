using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.CancelarAssinatura;

public sealed record CancelarAssinaturaCommand(Guid AssinaturaId);

public sealed class CancelarAssinaturaUseCase
{
    private readonly IAssinaturaRepository _assinaturaRepository;

    public CancelarAssinaturaUseCase(IAssinaturaRepository assinaturaRepository)
    {
        _assinaturaRepository = assinaturaRepository;
    }

    public async Task ExecutarAsync(
        CancelarAssinaturaCommand command,
        CancellationToken cancellationToken = default)
    {
        var assinatura = await _assinaturaRepository.ObterPorIdAsync(command.AssinaturaId, cancellationToken)
            ?? throw new KeyNotFoundException($"Assinatura '{command.AssinaturaId}' não encontrada.");

        assinatura.Cancelar(DateTime.UtcNow);

        await _assinaturaRepository.AtualizarAsync(assinatura, cancellationToken);
    }
}