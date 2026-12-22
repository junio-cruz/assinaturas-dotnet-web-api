using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;
using Assinaturas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assinaturas.Infrastructure.Repositories;

internal sealed class EfUsuarioRepository(AssinaturasDbContext dbContext) : IUsuarioRepository
{
    public async Task AdicionarAsync(Usuario usuario, CancellationToken cancellationToken = default)
    {
        // Não chama SaveChanges: a persistência ocorre junto com SalvarAlteracoesAsync
        // ou EnfileirarAsync na mesma transação.
        await dbContext.Usuarios.AddAsync(usuario, cancellationToken);
    }

    public async Task<Usuario?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<Usuario?> ObterPorEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var emailNormalizado = email.Trim().ToLowerInvariant();
        return await dbContext.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == emailNormalizado, cancellationToken);
    }
}
