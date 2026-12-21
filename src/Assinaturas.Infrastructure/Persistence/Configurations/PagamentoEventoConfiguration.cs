using Assinaturas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Assinaturas.Infrastructure.Persistence.Configurations;

internal sealed class PagamentoEventoConfiguration : IEntityTypeConfiguration<PagamentoEvento>
{
    public void Configure(EntityTypeBuilder<PagamentoEvento> builder)
    {
        builder.ToTable("pagamento_eventos");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.IdempotencyKey)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(e => e.TipoEvento)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(e => e.PayloadJson)
            .IsRequired();

        builder.Property(e => e.StatusProcessamento)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(e => e.RecebidoEmUtc)
            .IsRequired();

        builder.Property(e => e.ProcessadoEmUtc);

        builder.HasOne<Cobranca>()
            .WithMany()
            .HasForeignKey(e => e.CobrancaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.IdempotencyKey)
            .IsUnique();

        builder.HasIndex(e => e.CobrancaId);

        builder.HasIndex(e => e.StatusProcessamento);

        builder.HasIndex(e => e.RecebidoEmUtc);
    }
}
