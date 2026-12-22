using Assinaturas.Domain.Entities;

namespace Assinaturas.Domain.Repositories;

public interface IPlanoRepository
{
    Task<Plano?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AdicionarAsync(Plano plano, CancellationToken cancellationToken = default);
    Task<bool> ExisteNomeAsync(string nome, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Plano> Items, string? NextCursor)> ListarPaginadoAsync(
        int pageSize,
        string? cursor = null,
        string? nome = null,
        bool? ativo = null,
        CancellationToken cancellationToken = default);
}
