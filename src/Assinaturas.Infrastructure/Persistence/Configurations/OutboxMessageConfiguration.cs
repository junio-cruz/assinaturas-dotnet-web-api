using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Assinaturas.Infrastructure.Persistence.Configurations;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.TipoEvento)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(m => m.ConteudoJson)
            .IsRequired();

        builder.Property(m => m.TraceId)
            .HasMaxLength(64);

        builder.Property(m => m.CriadoEmUtc)
            .IsRequired();

        builder.HasIndex(m => new { m.PublicadoEmUtc, m.ProximaTentativaEmUtc, m.CriadoEmUtc });
    }
}
