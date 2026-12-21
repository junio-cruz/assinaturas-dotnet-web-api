namespace Notifications.Worker.Persistence;

public sealed class ProcessedNotification
{
    public Guid EventId { get; set; }
    public string TipoEvento { get; set; } = string.Empty;
    public DateTime ProcessadoEmUtc { get; set; }
}
