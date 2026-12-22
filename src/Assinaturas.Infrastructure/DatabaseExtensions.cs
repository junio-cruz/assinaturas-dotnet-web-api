using Assinaturas.Domain.Entities;
using Assinaturas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Assinaturas.Infrastructure;

public static class DatabaseExtensions
{
    public static async Task ApplyMigrationsAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AssinaturasDbContext>();
        await dbContext.Database.MigrateAsync();
        await EnsureAdminSeedAsync(dbContext, scope.ServiceProvider.GetRequiredService<IConfiguration>());
    }

    /// <summary>
    /// Garante um usuário Admin inicial (Auth:AdminEmail, default admin@local.dev)
    /// para que exista ao menos uma conta com acesso às rotas administrativas.
    /// </summary>
    private static async Task EnsureAdminSeedAsync(
        AssinaturasDbContext dbContext,
        IConfiguration configuration)
    {
        var adminEmail = (configuration["Auth:AdminEmail"] ?? "admin@local.dev")
            .Trim()
            .ToLowerInvariant();

        var existe = await dbContext.Usuarios.AnyAsync(u => u.Email == adminEmail);
        if (existe)
            return;

        dbContext.Usuarios.Add(new Usuario(
            Guid.NewGuid(),
            adminEmail,
            "Administrador",
            RoleUsuario.Admin,
            clienteId: null,
            DateTime.UtcNow));

        await dbContext.SaveChangesAsync();
    }
}
