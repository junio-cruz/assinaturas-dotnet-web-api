using Microsoft.EntityFrameworkCore;

namespace Notifications.Worker.Persistence;

public sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options)
    : DbContext(options)
{
    public DbSet<ProcessedNotification> ProcessedNotifications => Set<ProcessedNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProcessedNotification>(entity =>
        {
            entity.ToTable("processed_notifications");
            entity.HasKey(e => e.EventId);
            entity.Property(e => e.TipoEvento).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ProcessadoEmUtc).IsRequired();
        });
    }
}
