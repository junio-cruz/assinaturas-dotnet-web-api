using System.Text.Json;
using Assinaturas.Application.Common;
using Assinaturas.Application.Common.Messaging;
using Assinaturas.Application.Common.Telemetry;
using Assinaturas.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Assinaturas.Infrastructure.Messaging;

public sealed class EfOutboxStore(AssinaturasDbContext dbContext) : IOutboxStore
{
    public async Task EnfileirarAsync(
        string tipoEvento,
        string conteudoJson,
        CancellationToken cancellationToken = default)
    {
        dbContext.OutboxMessages.Add(new OutboxMessage
        {
            Id = Guid.NewGuid(),
            TipoEvento = tipoEvento,
            ConteudoJson = conteudoJson,
            TraceId = TraceContext.Current,
            CriadoEmUtc = DateTime.UtcNow,
            Tentativas = 0
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            throw new IdempotencyConflictException(
                "Requisição já processada para esta chave de idempotência.");
        }
    }

    public async Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        for (var inner = exception.InnerException; inner is not null; inner = inner.InnerException)
        {
            if (inner is SqliteException { SqliteErrorCode: 19 })
                return true;

            if (inner.Message.Contains("unique", StringComparison.OrdinalIgnoreCase) ||
                inner.Message.Contains("UNIQUE", StringComparison.Ordinal))
                return true;
        }

        return false;
    }
}
