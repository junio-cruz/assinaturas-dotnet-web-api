using Assinaturas.Domain.Entities;

namespace Assinaturas.Domain.Repositories;

public interface IAssinaturaRepository
{
    Task AdicionarAsync(Assinatura assinatura, CancellationToken cancellationToken = default);
    Task<Assinatura?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Assinatura?> ObterPorIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);
    Task AtualizarAsync(Assinatura assinatura, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Assinatura> Items, string? NextCursor)> ListarPaginadoAsync(
        int pageSize,
        string? cursor = null,
        Guid? clienteId = null,
        CancellationToken cancellationToken = default);
}
