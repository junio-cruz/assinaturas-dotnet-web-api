using System.Text.Json;

namespace Notifications.Worker.Notifications;

public interface INotificationHandler
{
    string TipoEvento { get; }

    EmailMessage BuildEmail(JsonElement payload);
}
