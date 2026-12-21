using Assinaturas.Domain.Common;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;
using Assinaturas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assinaturas.Infrastructure.Repositories;

internal sealed class EfClienteRepository(AssinaturasDbContext dbContext) : IClienteRepository
{
    public async Task AdicionarAsync(Cliente cliente, CancellationToken cancellationToken = default)
    {
        await dbContext.Clientes.AddAsync(cliente, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Cliente?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Clientes
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<Cliente?> ObterPorEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var emailNormalizado = email.Trim().ToLowerInvariant();
        return await dbContext.Clientes
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Email == emailNormalizado, cancellationToken);
    }

    public async Task<(IReadOnlyList<Cliente> Items, string? NextCursor)> ListarPaginadoAsync(
        int pageSize,
        string? cursor = null,
        CancellationToken cancellationToken = default)
    {
        pageSize = CursorPagination.ClampPageSize(pageSize);

        string? cursorKey = null;
        var cursorId = Guid.Empty;
        DateTime? cursorData = null;

        if (CursorCodec.TryDecode(cursor, out var key, out var id) &&
            long.TryParse(key, out var ticks) &&
            ticks > 0)
        {
            cursorKey = key;
            cursorId = id;
            cursorData = new DateTime(ticks, DateTimeKind.Utc);
        }

        var query = dbContext.Clientes.AsNoTracking().AsQueryable();

        if (cursorData.HasValue)
            query = query.Where(c => c.DataCadastroUtc >= cursorData.Value);

        var tieCount = cursorData.HasValue
            ? await query.CountAsync(c => c.DataCadastroUtc == cursorData.Value, cancellationToken)
            : 0;

        var rows = await query
            .OrderBy(c => c.DataCadastroUtc)
            .ThenBy(c => c.Id)
            .Take(pageSize + tieCount + 1)
            .ToListAsync(cancellationToken);

        return CursorPagination.Apply(
            rows,
            pageSize,
            c => c.DataCadastroUtc.Ticks.ToString(),
            c => c.Id,
            cursorKey,
            cursorId);
    }
}
