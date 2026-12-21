using System.Text.Json;

namespace Notifications.Worker.Notifications.Handlers;

public sealed class PaymentSucceededHandler : INotificationHandler
{
    public string TipoEvento => "payment.succeeded";

    public EmailMessage BuildEmail(JsonElement payload)
    {
        var nome = EmailTemplates.LerString(payload, "clienteNome");
        var email = EmailTemplates.LerString(payload, "clienteEmail");
        var valor = EmailTemplates.LerDecimal(payload, "valor");
        var pagoEmUtc = EmailTemplates.LerData(payload, "pagoEmUtc");
        var vencimentoUtc = EmailTemplates.LerData(payload, "vencimentoUtc");
        var recibo = EmailTemplates.LerString(payload, "reciboNumero");

        var detalhes = EmailTemplates.TabelaDetalhes(
        [
            ("Valor pago", Formatters.Moeda(valor)),
            ("Data do pagamento", Formatters.DataHora(pagoEmUtc)),
            ("Vencimento", Formatters.Data(vencimentoUtc)),
            ("Recibo nº", recibo)
        ]);

        var corpoHtml =
            EmailTemplates.Paragrafo($"Olá, <strong>{System.Net.WebUtility.HtmlEncode(nome)}</strong>!") +
            EmailTemplates.Paragrafo("Confirmamos o recebimento do seu pagamento. Este e-mail é seu comprovante:") +
            detalhes +
            EmailTemplates.Paragrafo("Guarde este e-mail para seus registros. Obrigado pela preferência!");

        var texto =
            $"Olá, {nome}! Pagamento de {Formatters.Moeda(valor)} confirmado em {Formatters.DataHora(pagoEmUtc)}. " +
            $"Recibo nº {recibo}. Vencimento: {Formatters.Data(vencimentoUtc)}.";

        return new EmailMessage(
            Para: email,
            Assunto: $"Pagamento confirmado — recibo {recibo}",
            Html: EmailTemplates.Layout("Pagamento confirmado", corpoHtml),
            Texto: texto);
    }
}
