using Assinaturas.Domain.Common;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;
using Assinaturas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assinaturas.Infrastructure.Repositories;

internal sealed class EfPagamentoEventoRepository(AssinaturasDbContext dbContext) : IPagamentoEventoRepository
{
    public async Task AdicionarAsync(PagamentoEvento evento, CancellationToken cancellationToken = default)
    {
        // Não chama SaveChanges: a persistência ocorre junto com o OutboxMessage
        // na mesma transação, garantindo o padrão Transactional Outbox.
        await dbContext.PagamentoEventos.AddAsync(evento, cancellationToken);
    }

    public async Task<PagamentoEvento?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.PagamentoEventos
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<PagamentoEvento?> ObterPorIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PagamentoEventos
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.IdempotencyKey == idempotencyKey, cancellationToken);
    }

    public async Task AtualizarAsync(PagamentoEvento evento, CancellationToken cancellationToken = default)
    {
        // Não chama SaveChanges: a persistência ocorre junto com o OutboxMessage
        // na mesma transação, garantindo o padrão Transactional Outbox.
        dbContext.PagamentoEventos.Update(evento);
    }
}
