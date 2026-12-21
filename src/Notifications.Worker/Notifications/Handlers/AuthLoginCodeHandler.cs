using System.Text.Json;

namespace Notifications.Worker.Notifications.Handlers;

public sealed class AuthLoginCodeHandler : INotificationHandler
{
    public string TipoEvento => "auth.login_code_requested";

    public EmailMessage BuildEmail(JsonElement payload)
    {
        var email = EmailTemplates.LerString(payload, "email");
        var codigo = EmailTemplates.LerString(payload, "codigo");
        var expiraEmUtc = EmailTemplates.LerData(payload, "expiraEmUtc");

        var corpoHtml =
            EmailTemplates.Paragrafo("Recebemos uma solicitação para acessar sua conta. Use o código abaixo para continuar:") +
            $"<p style=\"margin:16px 0;text-align:center;\"><span style=\"display:inline-block;padding:12px 24px;background-color:#292524;color:#fdba74;font-size:28px;font-weight:bold;letter-spacing:6px;border-radius:8px;\">{System.Net.WebUtility.HtmlEncode(codigo)}</span></p>" +
            EmailTemplates.Paragrafo($"Este código é válido até <strong>{Formatters.DataHora(expiraEmUtc)}</strong>. Se você não solicitou este acesso, ignore este e-mail.");

        var texto =
            $"Seu código de acesso é {codigo}. Válido até {Formatters.DataHora(expiraEmUtc)}. " +
            "Se você não solicitou, ignore este e-mail.";

        return new EmailMessage(
            Para: email,
            Assunto: $"Seu código de acesso: {codigo}",
            Html: EmailTemplates.Layout("Código de acesso", corpoHtml),
            Texto: texto);
    }
}
