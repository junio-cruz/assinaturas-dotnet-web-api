using Assinaturas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Assinaturas.Infrastructure.Persistence.Configurations;

internal sealed class PlanoConfiguration : IEntityTypeConfiguration<Plano>
{
    public void Configure(EntityTypeBuilder<Plano> builder)
    {
        builder.ToTable("planos");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Nome)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(p => p.PrecoMensal)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(p => p.Ativo)
            .IsRequired();

        builder.HasData(new
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Nome = "Pro Mensal",
            PrecoMensal = 199.90m,
            Ativo = true
        });
    }
}