using Assinaturas.Domain.Common;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Infrastructure.Repositories;

public sealed class InMemoryPlanoRepository : IPlanoRepository
{
    private static readonly List<Plano> Planos =
    [
        new Plano(Guid.Parse("11111111-1111-1111-1111-111111111111"), "Pro Mensal", 199.90m)
    ];

    public Task AdicionarAsync(Plano plano, CancellationToken cancellationToken = default)
    {
        Planos.Add(plano);
        return Task.CompletedTask;
    }

    public Task<bool> ExisteNomeAsync(string nome, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Planos.Any(p => p.Nome == nome));
    }

    public Task<Plano?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Plano?>(Planos.FirstOrDefault(p => p.Id == id));
    }

    public Task<(IReadOnlyList<Plano> Items, string? NextCursor)> ListarPaginadoAsync(
        int pageSize,
        string? cursor = null,
        string? nome = null,
        bool? ativo = null,
        CancellationToken cancellationToken = default)
    {
        pageSize = CursorPagination.ClampPageSize(pageSize);

        string? cursorKey = null;
        var cursorId = Guid.Empty;

        if (CursorCodec.TryDecode(cursor, out var key, out var id))
        {
            cursorKey = key;
            cursorId = id;
        }

        var query = Planos.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(nome))
            query = query.Where(p => p.Nome.Contains(nome, StringComparison.OrdinalIgnoreCase));

        if (ativo.HasValue)
            query = query.Where(p => p.Ativo == ativo.Value);

        if (cursorKey is not null)
            query = query.Where(p => string.CompareOrdinal(p.Nome, cursorKey) >= 0);

        var tieCount = cursorKey is not null
            ? query.Count(p => p.Nome == cursorKey)
            : 0;

        var rows = query
            .OrderBy(p => p.Nome, StringComparer.Ordinal)
            .ThenBy(p => p.Id)
            .Take(pageSize + tieCount + 1)
            .ToList();

        return Task.FromResult(CursorPagination.Apply(
            rows,
            pageSize,
            p => p.Nome,
            p => p.Id,
            cursorKey,
            cursorId));
    }
}
