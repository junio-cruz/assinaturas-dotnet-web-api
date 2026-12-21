using Assinaturas.Domain.Entities;

namespace Assinaturas.Domain.Repositories;

public interface IClienteRepository
{
    Task AdicionarAsync(Cliente cliente, CancellationToken cancellationToken = default);
    Task<Cliente?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Cliente?> ObterPorEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Cliente> Items, string? NextCursor)> ListarPaginadoAsync(
        int pageSize,
        string? cursor = null,
        CancellationToken cancellationToken = default);
}
