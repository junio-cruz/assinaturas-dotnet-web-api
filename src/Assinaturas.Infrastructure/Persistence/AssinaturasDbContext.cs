using Assinaturas.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Assinaturas.Infrastructure.Persistence;

public sealed class AssinaturasDbContext(DbContextOptions<AssinaturasDbContext> options)
    : DbContext(options)
{
    public DbSet<Plano> Planos => Set<Plano>();
    public DbSet<Assinatura> Assinaturas => Set<Assinatura>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Cobranca> Cobrancas => Set<Cobranca>();
    public DbSet<PagamentoEvento> PagamentoEventos => Set<PagamentoEvento>();
    public DbSet<DesafioLogin> DesafiosLogin => Set<DesafioLogin>();
    public DbSet<SessaoAuth> SessoesAuth => Set<SessaoAuth>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AssinaturasDbContext).Assembly);
    }
}