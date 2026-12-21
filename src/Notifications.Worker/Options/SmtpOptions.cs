namespace Notifications.Worker.Options;

public sealed class SmtpOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string From { get; set; } = "noreply@assinaturas.local";
    public string FromName { get; set; } = "Plataforma de Assinaturas";
    public bool EnableSsl { get; set; }
}
