using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Notifications.Worker.Options;

namespace Notifications.Worker.Notifications;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly SmtpOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task EnviarAsync(EmailMessage mensagem, CancellationToken cancellationToken = default)
    {
        var email = new MimeMessage();
        email.From.Add(new MailboxAddress(_options.FromName, _options.From));
        email.To.Add(MailboxAddress.Parse(mensagem.Para));
        email.Subject = mensagem.Assunto;

        var builder = new BodyBuilder
        {
            HtmlBody = mensagem.Html,
            TextBody = mensagem.Texto
        };
        email.Body = builder.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(
            _options.Host,
            _options.Port,
            _options.EnableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(_options.UserName))
            await client.AuthenticateAsync(_options.UserName, _options.Password, cancellationToken);

        await client.SendAsync(email, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);

        _logger.LogInformation("E-mail '{Assunto}' enviado para {Destinatario} via SMTP {Host}:{Port}.",
            mensagem.Assunto, mensagem.Para, _options.Host, _options.Port);
    }
}
