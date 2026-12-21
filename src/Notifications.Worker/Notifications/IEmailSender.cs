namespace Notifications.Worker.Notifications;

public interface IEmailSender
{
    Task EnviarAsync(EmailMessage mensagem, CancellationToken cancellationToken = default);
}
