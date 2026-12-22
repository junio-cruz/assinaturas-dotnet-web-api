using Assinaturas.Domain.Common;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;
using Assinaturas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assinaturas.Infrastructure.Repositories;

internal sealed class EfPlanoRepository(AssinaturasDbContext dbContext) : IPlanoRepository
{
    public async Task<Plano?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Planos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task AdicionarAsync(Plano plano, CancellationToken cancellationToken = default)
    {
        dbContext.Planos.Add(plano);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> ExisteNomeAsync(string nome, CancellationToken cancellationToken = default)
    {
        return dbContext.Planos
            .AsNoTracking()
            .AnyAsync(p => p.Nome == nome, cancellationToken);
    }

    public async Task<(IReadOnlyList<Plano> Items, string? NextCursor)> ListarPaginadoAsync(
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

        var query = dbContext.Planos.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(nome))
            query = query.Where(p => p.Nome.Contains(nome));

        if (ativo.HasValue)
            query = query.Where(p => p.Ativo == ativo.Value);

        if (cursorKey is not null)
            query = query.Where(p => string.Compare(p.Nome, cursorKey) >= 0);

        var tieCount = cursorKey is not null
            ? await query.CountAsync(p => p.Nome == cursorKey, cancellationToken)
            : 0;

        var rows = await query
            .OrderBy(p => p.Nome)
            .ThenBy(p => p.Id)
            .Take(pageSize + tieCount + 1)
            .ToListAsync(cancellationToken);

        return CursorPagination.Apply(
            rows,
            pageSize,
            p => p.Nome,
            p => p.Id,
            cursorKey,
            cursorId);
    }
}
