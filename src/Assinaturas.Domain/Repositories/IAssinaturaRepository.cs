using Assinaturas.Domain.Entities;

namespace Assinaturas.Domain.Repositories;

public interface IAssinaturaRepository
{
    Task AdicionarAsync(Assinatura assinatura, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Assinatura> Items, int TotalCount)> ListarPaginadoAsync(
        int page,
        int pageSize,
        Guid? clienteId = null,
        CancellationToken cancellationToken = default);
    Task<Assinatura?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AtualizarAsync(Assinatura assinatura, CancellationToken cancellationToken = default);
}   