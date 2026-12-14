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
}