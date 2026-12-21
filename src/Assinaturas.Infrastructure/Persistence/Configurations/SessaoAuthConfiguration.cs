using Assinaturas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Assinaturas.Infrastructure.Persistence.Configurations;

internal sealed class SessaoAuthConfiguration : IEntityTypeConfiguration<SessaoAuth>
{
    public void Configure(EntityTypeBuilder<SessaoAuth> builder)
    {
        builder.ToTable("sessoes_auth");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Email)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(s => s.CriadoEmUtc).IsRequired();
        builder.Property(s => s.ExpiraEmUtc).IsRequired();

        builder.HasIndex(s => s.Email);
        builder.HasIndex(s => s.ExpiraEmUtc);
    }
}
