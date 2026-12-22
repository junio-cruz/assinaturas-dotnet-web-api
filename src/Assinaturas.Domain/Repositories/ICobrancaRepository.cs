using Assinaturas.Domain.Entities;

namespace Assinaturas.Domain.Repositories;

public interface ICobrancaRepository
{
    Task AdicionarAsync(Cobranca cobranca, CancellationToken cancellationToken = default);
    Task<Cobranca?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Cobranca?> ObterPorIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);
    Task AtualizarAsync(Cobranca cobranca, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Cobranca> Items, string? NextCursor)> ListarPaginadoAsync(
        int pageSize,
        string? cursor = null,
        StatusCobranca? status = null,
        Guid? assinaturaId = null,
        Guid? clienteId = null,
        CancellationToken cancellationToken = default);
}
