using Assinaturas.Domain.Common;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;
using Assinaturas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assinaturas.Infrastructure.Repositories;

internal sealed class EfAssinaturaRepository(AssinaturasDbContext dbContext) : IAssinaturaRepository
{
    public async Task AdicionarAsync(Assinatura assinatura, CancellationToken cancellationToken = default)
    {
        // Não chama SaveChanges: a persistência ocorre junto com o OutboxMessage
        // na mesma transação, garantindo o padrão Transactional Outbox.
        await dbContext.Assinaturas.AddAsync(assinatura, cancellationToken);
    }

    public async Task<Assinatura?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Assinaturas.FindAsync(id, cancellationToken);
    }

    public async Task<Assinatura?> ObterPorIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Assinaturas
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.IdempotencyKey == idempotencyKey, cancellationToken);
    }

    public async Task AtualizarAsync(Assinatura assinatura, CancellationToken cancellationToken = default)
    {
        // Não chama SaveChanges: a persistência ocorre junto com o OutboxMessage
        // na mesma transação, garantindo o padrão Transactional Outbox.
        dbContext.Assinaturas.Update(assinatura);
    }

    public async Task<(IReadOnlyList<Assinatura> Items, string? NextCursor)> ListarPaginadoAsync(
        int pageSize,
        string? cursor = null,
        Guid? clienteId = null,
        CancellationToken cancellationToken = default)
    {
        pageSize = CursorPagination.ClampPageSize(pageSize);

        string? cursorKey = null;
        var cursorId = Guid.Empty;
        DateTime? cursorInicio = null;

        if (CursorCodec.TryDecode(cursor, out var key, out var id) &&
            long.TryParse(key, out var ticks) &&
            ticks > 0)
        {
            cursorKey = key;
            cursorId = id;
            cursorInicio = new DateTime(ticks, DateTimeKind.Utc);
        }

        var query = dbContext.Assinaturas.AsNoTracking().AsQueryable();

        if (clienteId.HasValue)
            query = query.Where(a => a.ClienteId == clienteId.Value);

        if (cursorInicio.HasValue)
            query = query.Where(a => a.DataInicioUtc >= cursorInicio.Value);

        var tieCount = cursorInicio.HasValue
            ? await query.CountAsync(a => a.DataInicioUtc == cursorInicio.Value, cancellationToken)
            : 0;

        var rows = await query
            .OrderBy(a => a.DataInicioUtc)
            .ThenBy(a => a.Id)
            .Take(pageSize + tieCount + 1)
            .ToListAsync(cancellationToken);

        return CursorPagination.Apply(
            rows,
            pageSize,
            a => a.DataInicioUtc.Ticks.ToString(),
            a => a.Id,
            cursorKey,
            cursorId);
    }
}
