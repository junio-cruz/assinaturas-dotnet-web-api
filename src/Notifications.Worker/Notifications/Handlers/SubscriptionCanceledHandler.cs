using System.Text.Json;

namespace Notifications.Worker.Notifications.Handlers;

public sealed class SubscriptionCanceledHandler : INotificationHandler
{
    public string TipoEvento => "subscription.canceled";

    public EmailMessage BuildEmail(JsonElement payload)
    {
        var nome = EmailTemplates.LerString(payload, "clienteNome");
        var email = EmailTemplates.LerString(payload, "clienteEmail");
        var planoNome = EmailTemplates.LerString(payload, "planoNome");
        var motivo = EmailTemplates.LerStringOuNulo(payload, "motivo");
        var canceladoEmUtc = EmailTemplates.LerData(payload, "canceladoEmUtc");
        var acessoAteUtc = EmailTemplates.LerData(payload, "acessoAteUtc");

        var detalhes = new List<(string, string)>
        {
            ("Plano", planoNome),
            ("Cancelada em", Formatters.DataHora(canceladoEmUtc)),
            ("Acesso ativo até", Formatters.Data(acessoAteUtc))
        };

        if (!string.IsNullOrWhiteSpace(motivo))
            detalhes.Add(("Motivo", motivo));

        var corpoHtml =
            EmailTemplates.Paragrafo($"Olá, <strong>{System.Net.WebUtility.HtmlEncode(nome)}</strong>.") +
            EmailTemplates.Paragrafo("Confirmamos o cancelamento da sua assinatura:") +
            EmailTemplates.TabelaDetalhes(detalhes) +
            EmailTemplates.Paragrafo("Sentiremos sua falta. Se mudar de ideia, você pode assinar novamente a qualquer momento.");

        var texto =
            $"Olá, {nome}! Sua assinatura do plano {planoNome} foi cancelada em {Formatters.DataHora(canceladoEmUtc)}. " +
            $"Acesso ativo até {Formatters.Data(acessoAteUtc)}." +
            (string.IsNullOrWhiteSpace(motivo) ? string.Empty : $" Motivo: {motivo}.");

        return new EmailMessage(
            Para: email,
            Assunto: $"Assinatura {planoNome} cancelada",
            Html: EmailTemplates.Layout("Assinatura cancelada", corpoHtml),
            Texto: texto);
    }
}
