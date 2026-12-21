using System.Text.Json;

namespace Notifications.Worker.Notifications.Handlers;

public sealed class SubscriptionCreatedHandler : INotificationHandler
{
    public string TipoEvento => "subscription.created";

    public EmailMessage BuildEmail(JsonElement payload)
    {
        var nome = EmailTemplates.LerString(payload, "clienteNome");
        var email = EmailTemplates.LerString(payload, "clienteEmail");
        var planoNome = EmailTemplates.LerString(payload, "planoNome");
        var valorMensal = EmailTemplates.LerDecimal(payload, "valorMensal");
        var inicioUtc = EmailTemplates.LerData(payload, "inicioUtc");
        var proximaCobrancaUtc = EmailTemplates.LerData(payload, "proximaCobrancaUtc");

        var detalhes = EmailTemplates.TabelaDetalhes(
        [
            ("Plano", planoNome),
            ("Valor mensal", Formatters.Moeda(valorMensal)),
            ("Início da assinatura", Formatters.Data(inicioUtc)),
            ("Próxima cobrança", Formatters.Data(proximaCobrancaUtc))
        ]);

        var corpoHtml =
            EmailTemplates.Paragrafo($"Olá, <strong>{System.Net.WebUtility.HtmlEncode(nome)}</strong>! Bem-vindo(a) à plataforma.") +
            EmailTemplates.Paragrafo("Sua assinatura foi criada com sucesso. Confira o resumo abaixo:") +
            detalhes +
            EmailTemplates.Paragrafo("Você receberá um e-mail de confirmação a cada pagamento aprovado.");

        var texto =
            $"Olá, {nome}! Sua assinatura do plano {planoNome} ({Formatters.Moeda(valorMensal)}/mês) foi criada. " +
            $"Início: {Formatters.Data(inicioUtc)}. Próxima cobrança: {Formatters.Data(proximaCobrancaUtc)}.";

        return new EmailMessage(
            Para: email,
            Assunto: $"Assinatura {planoNome} ativada com sucesso",
            Html: EmailTemplates.Layout("Assinatura criada", corpoHtml),
            Texto: texto);
    }
}
