using Assinaturas.Domain.Common;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;
using Assinaturas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assinaturas.Infrastructure.Repositories;

internal sealed class EfCobrancaRepository(AssinaturasDbContext dbContext) : ICobrancaRepository
{
    public async Task AdicionarAsync(Cobranca cobranca, CancellationToken cancellationToken = default)
    {
        // Não chama SaveChanges: a persistência ocorre junto com o OutboxMessage
        // (ou SalvarAlteracoesAsync) na mesma transação.
        await dbContext.Cobrancas.AddAsync(cobranca, cancellationToken);
    }

    public async Task<Cobranca?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Cobrancas
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<Cobranca?> ObterPorIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Cobrancas
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.IdempotencyKey == idempotencyKey, cancellationToken);
    }

    public async Task AtualizarAsync(Cobranca cobranca, CancellationToken cancellationToken = default)
    {
        // Não chama SaveChanges: a persistência ocorre junto com o OutboxMessage
        // na mesma transação, garantindo o padrão Transactional Outbox.
        dbContext.Cobrancas.Update(cobranca);
    }

    public async Task<(IReadOnlyList<Cobranca> Items, string? NextCursor)> ListarPaginadoAsync(
        int pageSize,
        string? cursor = null,
        StatusCobranca? status = null,
        Guid? assinaturaId = null,
        Guid? clienteId = null,
        CancellationToken cancellationToken = default)
    {
        pageSize = CursorPagination.ClampPageSize(pageSize);

        string? cursorKey = null;
        var cursorId = Guid.Empty;
        DateTime? cursorVencimento = null;

        if (CursorCodec.TryDecode(cursor, out var key, out var id) &&
            long.TryParse(key, out var ticks) &&
            ticks > 0)
        {
            cursorKey = key;
            cursorId = id;
            cursorVencimento = new DateTime(ticks, DateTimeKind.Utc);
        }

        var query = dbContext.Cobrancas.AsNoTracking().AsQueryable();

        if (status.HasValue)
            query = query.Where(c => c.Status == status.Value);

        if (assinaturaId.HasValue)
            query = query.Where(c => c.AssinaturaId == assinaturaId.Value);

        if (clienteId.HasValue)
        {
            var assinaturaIds = dbContext.Assinaturas
                .Where(a => a.ClienteId == clienteId.Value)
                .Select(a => a.Id);
            query = query.Where(c => assinaturaIds.Contains(c.AssinaturaId));
        }

        if (cursorVencimento.HasValue)
            query = query.Where(c => c.VencimentoUtc >= cursorVencimento.Value);

        var tieCount = cursorVencimento.HasValue
            ? await query.CountAsync(c => c.VencimentoUtc == cursorVencimento.Value, cancellationToken)
            : 0;

        var rows = await query
            .OrderBy(c => c.VencimentoUtc)
            .ThenBy(c => c.Id)
            .Take(pageSize + tieCount + 1)
            .ToListAsync(cancellationToken);

        return CursorPagination.Apply(
            rows,
            pageSize,
            c => c.VencimentoUtc.Ticks.ToString(),
            c => c.Id,
            cursorKey,
            cursorId);
    }
}
