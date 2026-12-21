using Assinaturas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Assinaturas.Infrastructure.Persistence.Configurations;

internal sealed class CobrancaConfiguration : IEntityTypeConfiguration<Cobranca>
{
    public void Configure(EntityTypeBuilder<Cobranca> builder)
    {
        builder.ToTable("cobrancas");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Valor)
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(c => c.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(c => c.VencimentoUtc)
            .IsRequired();

        builder.Property(c => c.PagoEmUtc);

        builder.Property(c => c.IdempotencyKey)
            .HasMaxLength(128);

        builder.Property(c => c.Versao)
            .IsConcurrencyToken();

        builder.HasOne<Assinatura>()
            .WithMany()
            .HasForeignKey(c => c.AssinaturaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.AssinaturaId);

        builder.HasIndex(c => c.Status);

        builder.HasIndex(c => new { c.Status, c.VencimentoUtc });

        builder.HasIndex(c => c.VencimentoUtc);

        builder.HasIndex(c => c.IdempotencyKey)
            .IsUnique()
            .HasFilter("\"IdempotencyKey\" IS NOT NULL");
    }
}
