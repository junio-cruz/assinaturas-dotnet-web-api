using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.CriarAssinatura;

public sealed class CriarAssinaturaUseCase
{
    private readonly IPlanoRepository _planoRepository;
    private readonly IAssinaturaRepository _assinaturaRepository;

    public CriarAssinaturaUseCase(
        IPlanoRepository planoRepository,
        IAssinaturaRepository assinaturaRepository)
    {
        _planoRepository = planoRepository;
        _assinaturaRepository = assinaturaRepository;
    }

    public async Task<CriarAssinaturaResult> ExecutarAsync(
        CriarAssinaturaCommand command,
        CancellationToken cancellationToken = default)
    {
        var plano = await _planoRepository.ObterPorIdAsync(command.PlanoId, cancellationToken)
            ?? throw new KeyNotFoundException("Plano não encontrado.");

        if (!plano.Ativo)
            throw new InvalidOperationException("Não é possível assinar um plano inativo.");

        var assinatura = new Assinatura(
            Guid.NewGuid(),
            command.ClienteId,
            plano.Id,
            DateTime.UtcNow);

        await _assinaturaRepository.AdicionarAsync(assinatura, cancellationToken);

        return new CriarAssinaturaResult(
            assinatura.Id,
            assinatura.ClienteId,
            assinatura.PlanoId,
            assinatura.Status,
            assinatura.DataInicioUtc);
    }
}