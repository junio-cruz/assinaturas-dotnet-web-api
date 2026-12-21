using Assinaturas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Assinaturas.Infrastructure.Persistence.Configurations;

internal sealed class DesafioLoginConfiguration : IEntityTypeConfiguration<DesafioLogin>
{
    public void Configure(EntityTypeBuilder<DesafioLogin> builder)
    {
        builder.ToTable("desafios_login");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Email)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(d => d.CodigoHash)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(d => d.CriadoEmUtc).IsRequired();
        builder.Property(d => d.ExpiraEmUtc).IsRequired();
        builder.Property(d => d.Tentativas).IsRequired();

        builder.HasIndex(d => new { d.Email, d.ExpiraEmUtc });
        builder.HasIndex(d => d.CriadoEmUtc);
    }
}
