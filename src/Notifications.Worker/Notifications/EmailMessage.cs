namespace Notifications.Worker.Notifications;

public sealed record EmailMessage(
    string Para,
    string Assunto,
    string Html,
    string Texto);
