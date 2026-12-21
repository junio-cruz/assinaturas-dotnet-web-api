using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;
using Assinaturas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assinaturas.Infrastructure.Repositories;

internal sealed class EfSessaoAuthRepository(AssinaturasDbContext dbContext) : ISessaoAuthRepository
{
    public async Task AdicionarAsync(SessaoAuth sessao, CancellationToken cancellationToken = default)
    {
        await dbContext.SessoesAuth.AddAsync(sessao, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<SessaoAuth?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.SessoesAuth
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task AtualizarAsync(SessaoAuth sessao, CancellationToken cancellationToken = default)
    {
        dbContext.SessoesAuth.Update(sessao);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
