using Assinaturas.Domain.Common;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Infrastructure.Repositories;

public sealed class InMemoryAssinaturaRepository : IAssinaturaRepository
{
    private static readonly List<Assinatura> Assinaturas = [];

    public Task AdicionarAsync(Assinatura assinatura, CancellationToken cancellationToken = default)
    {
        Assinaturas.Add(assinatura);
        return Task.CompletedTask;
    }

    public Task<Assinatura?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Assinatura?>(Assinaturas.FirstOrDefault(a => a.Id == id));
    }

    public Task<Assinatura?> ObterPorIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Assinatura?>(
            Assinaturas.FirstOrDefault(a => a.IdempotencyKey == idempotencyKey));
    }

    public Task AtualizarAsync(Assinatura assinatura, CancellationToken cancellationToken = default)
    {
        var index = Assinaturas.FindIndex(a => a.Id == assinatura.Id);
        if (index >= 0)
        {
            Assinaturas[index] = assinatura;
        }
        return Task.CompletedTask;
    }

    public Task<(IReadOnlyList<Assinatura> Items, string? NextCursor)> ListarPaginadoAsync(
        int pageSize,
        string? cursor = null,
        Guid? clienteId = null,
        CancellationToken cancellationToken = default)
    {
        pageSize = CursorPagination.ClampPageSize(pageSize);

        string? cursorKey = null;
        var cursorId = Guid.Empty;

        if (CursorCodec.TryDecode(cursor, out var key, out var id) &&
            long.TryParse(key, out var ticks) &&
            ticks > 0)
        {
            cursorKey = key;
            cursorId = id;
        }

        var query = Assinaturas.AsEnumerable();

        if (clienteId.HasValue)
            query = query.Where(a => a.ClienteId == clienteId.Value);

        var cursorDate = cursorKey is not null
            ? new DateTime(long.Parse(cursorKey), DateTimeKind.Utc)
            : (DateTime?)null;

        if (cursorDate.HasValue)
            query = query.Where(a => a.DataInicioUtc >= cursorDate.Value);

        var tieCount = cursorDate.HasValue
            ? query.Count(a => a.DataInicioUtc == cursorDate.Value)
            : 0;

        var rows = query
            .OrderBy(a => a.DataInicioUtc)
            .ThenBy(a => a.Id)
            .Take(pageSize + tieCount + 1)
            .ToList();

        return Task.FromResult(CursorPagination.Apply(
            rows,
            pageSize,
            a => a.DataInicioUtc.Ticks.ToString(),
            a => a.Id,
            cursorKey,
            cursorId));
    }
}
