using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;
using Assinaturas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assinaturas.Infrastructure.Repositories;

internal sealed class EfAssinaturaRepository(AssinaturasDbContext dbContext) : IAssinaturaRepository
{
    public async Task AdicionarAsync(Assinatura assinatura, CancellationToken cancellationToken = default)
    {
        await dbContext.Assinaturas.AddAsync(assinatura, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Assinatura?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Assinaturas.FindAsync(id, cancellationToken);
    }

    public async Task AtualizarAsync(Assinatura assinatura, CancellationToken cancellationToken = default)
    {
        dbContext.Assinaturas.Update(assinatura);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Assinatura> Items, int TotalCount)> ListarPaginadoAsync(
    int page,
    int pageSize,
    Guid? clienteId = null,
    CancellationToken cancellationToken = default)
    {
        var query = dbContext.Assinaturas
            .AsNoTracking()
            .AsQueryable();

        if (clienteId.HasValue && clienteId.Value != Guid.Empty)
            query = query.Where(a => a.ClienteId == clienteId.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(a => a.DataInicioUtc)
            .ThenBy(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
