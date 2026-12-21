using Assinaturas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Assinaturas.Infrastructure.Persistence.Configurations;

internal sealed class AssinaturaConfiguration : IEntityTypeConfiguration<Assinatura>
{
    public void Configure(EntityTypeBuilder<Assinatura> builder)
    {
        builder.ToTable("assinaturas");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.ClienteId)
            .IsRequired();

        builder.Property(a => a.PlanoId)
            .IsRequired();

        builder.Property(a => a.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.DataInicioUtc)
            .IsRequired();

        builder.Property(a => a.DataCancelamentoUtc);

        builder.Property(a => a.IdempotencyKey)
            .HasMaxLength(128);

        builder.Property(a => a.Versao)
            .IsConcurrencyToken();

        builder.HasOne<Plano>()
            .WithMany()
            .HasForeignKey(a => a.PlanoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.ClienteId);

        builder.HasIndex(a => a.DataInicioUtc);

        builder.HasIndex(a => a.IdempotencyKey)
            .IsUnique()
            .HasFilter("\"IdempotencyKey\" IS NOT NULL");
    }
}