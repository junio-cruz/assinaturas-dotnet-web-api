using System.Text.Json;

namespace Notifications.Worker.Notifications.Handlers;

public sealed class PaymentFailedHandler : INotificationHandler
{
    public string TipoEvento => "payment.failed";

    public EmailMessage BuildEmail(JsonElement payload)
    {
        var nome = EmailTemplates.LerString(payload, "clienteNome");
        var email = EmailTemplates.LerString(payload, "clienteEmail");
        var valor = EmailTemplates.LerDecimal(payload, "valor");
        var vencimentoUtc = EmailTemplates.LerData(payload, "vencimentoUtc");
        var ocorridoEmUtc = EmailTemplates.LerData(payload, "ocorridoEmUtc");

        var detalhes = EmailTemplates.TabelaDetalhes(
        [
            ("Valor", Formatters.Moeda(valor)),
            ("Vencimento", Formatters.Data(vencimentoUtc)),
            ("Data da falha", Formatters.DataHora(ocorridoEmUtc ?? DateTime.UtcNow))
        ]);

        var corpoHtml =
            EmailTemplates.Paragrafo($"Olá, <strong>{System.Net.WebUtility.HtmlEncode(nome)}</strong>!") +
            EmailTemplates.Paragrafo("Não conseguimos processar o pagamento da sua fatura. Verifique sua forma de pagamento e tente novamente.") +
            detalhes +
            EmailTemplates.Paragrafo("Se o problema persistir, fale com nosso suporte.");

        var texto =
            $"Olá, {nome}! O pagamento de {Formatters.Moeda(valor)} falhou. " +
            $"Vencimento: {Formatters.Data(vencimentoUtc)}.";

        return new EmailMessage(
            Para: email,
            Assunto: "Pagamento não processado — ação necessária",
            Html: EmailTemplates.Layout("Pagamento não processado", corpoHtml),
            Texto: texto);
    }
}
