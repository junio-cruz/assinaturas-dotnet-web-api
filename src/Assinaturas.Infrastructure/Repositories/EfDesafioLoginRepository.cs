using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;
using Assinaturas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assinaturas.Infrastructure.Repositories;

internal sealed class EfDesafioLoginRepository(AssinaturasDbContext dbContext) : IDesafioLoginRepository
{
    public async Task AdicionarAsync(DesafioLogin desafio, CancellationToken cancellationToken = default)
    {
        // Não chama SaveChanges: a persistência ocorre junto com o OutboxMessage
        // na mesma transação, garantindo o padrão Transactional Outbox.
        await dbContext.DesafiosLogin.AddAsync(desafio, cancellationToken);
    }

    public async Task<DesafioLogin?> ObterAtivoMaisRecenteAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var emailNormalizado = email.Trim().ToLowerInvariant();

        return await dbContext.DesafiosLogin
            .Where(d => d.Email == emailNormalizado && d.UsadoEmUtc == null && d.RevogadoEmUtc == null)
            .OrderByDescending(d => d.CriadoEmUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AtualizarAsync(DesafioLogin desafio, CancellationToken cancellationToken = default)
    {
        dbContext.DesafiosLogin.Update(desafio);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RevogarAtivosDoEmailAsync(
        string email,
        DateTime revogadoEmUtc,
        CancellationToken cancellationToken = default)
    {
        var emailNormalizado = email.Trim().ToLowerInvariant();

        await dbContext.DesafiosLogin
            .Where(d => d.Email == emailNormalizado && d.UsadoEmUtc == null && d.RevogadoEmUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(d => d.RevogadoEmUtc, revogadoEmUtc),
                cancellationToken);
    }
}
