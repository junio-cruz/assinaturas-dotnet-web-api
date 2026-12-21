using System.Text.Json;

namespace Notifications.Worker.Notifications.Handlers;

public sealed class PaymentRefundedHandler : INotificationHandler
{
    public string TipoEvento => "payment.refunded";

    public EmailMessage BuildEmail(JsonElement payload)
    {
        var nome = EmailTemplates.LerString(payload, "clienteNome");
        var email = EmailTemplates.LerString(payload, "clienteEmail");
        var valor = EmailTemplates.LerDecimal(payload, "valor");
        var estornadoEmUtc = EmailTemplates.LerData(payload, "estornadoEmUtc");
        var motivo = EmailTemplates.LerStringOuNulo(payload, "motivo");

        var detalhes = new List<(string, string)>
        {
            ("Valor estornado", Formatters.Moeda(valor)),
            ("Data do estorno", Formatters.DataHora(estornadoEmUtc))
        };

        if (!string.IsNullOrWhiteSpace(motivo))
            detalhes.Add(("Motivo", motivo));

        var corpoHtml =
            EmailTemplates.Paragrafo($"Olá, <strong>{System.Net.WebUtility.HtmlEncode(nome)}</strong>!") +
            EmailTemplates.Paragrafo("Informamos que o estorno do seu pagamento foi processado:") +
            EmailTemplates.TabelaDetalhes(detalhes) +
            EmailTemplates.Paragrafo("O valor será devolvido conforme as condições da sua forma de pagamento. Qualquer dúvida, fale com o suporte.");

        var texto =
            $"Olá, {nome}! Estorno de {Formatters.Moeda(valor)} processado em {Formatters.DataHora(estornadoEmUtc)}." +
            (string.IsNullOrWhiteSpace(motivo) ? string.Empty : $" Motivo: {motivo}.");

        return new EmailMessage(
            Para: email,
            Assunto: $"Estorno processado — {Formatters.Moeda(valor)}",
            Html: EmailTemplates.Layout("Estorno processado", corpoHtml),
            Texto: texto);
    }
}
