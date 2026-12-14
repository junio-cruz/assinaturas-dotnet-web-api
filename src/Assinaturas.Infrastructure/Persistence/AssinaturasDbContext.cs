using Assinaturas.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Assinaturas.Infrastructure.Persistence;

public sealed class AssinaturasDbContext(DbContextOptions<AssinaturasDbContext> options)
    : DbContext(options)
{
    public DbSet<Plano> Planos => Set<Plano>();
    public DbSet<Assinatura> Assinaturas => Set<Assinatura>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AssinaturasDbContext).Assembly);
    }
}