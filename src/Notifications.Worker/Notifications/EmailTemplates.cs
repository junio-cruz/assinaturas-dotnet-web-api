using System.Net;
using System.Text.Json;

namespace Notifications.Worker.Notifications;

public static class EmailTemplates
{
    private const string CorPrimaria = "#c2410c";
    private const string CorTexto = "#1c1917";

    public static string Layout(string titulo, string corpoHtml)
    {
        return $$"""
            <!DOCTYPE html>
            <html lang="pt-BR">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"></head>
            <body style="margin:0;padding:0;background-color:#f5f5f4;font-family:Arial,Helvetica,sans-serif;color:{{CorTexto}};">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background-color:#f5f5f4;padding:24px 0;">
                <tr><td align="center">
                  <table role="presentation" width="600" cellpadding="0" cellspacing="0" style="max-width:600px;width:100%;background-color:#ffffff;border-radius:8px;overflow:hidden;border:1px solid #e7e5e4;">
                    <tr><td style="background-color:#292524;padding:20px 32px;">
                      <span style="color:#fdba74;font-size:18px;font-weight:bold;letter-spacing:0.5px;">Assinaturas</span>
                    </td></tr>
                    <tr><td style="padding:32px;">
                      <h1 style="margin:0 0 16px;font-size:20px;color:{{CorPrimaria}};">{{titulo}}</h1>
                      {{corpoHtml}}
                    </td></tr>
                    <tr><td style="padding:16px 32px;background-color:#fafaf9;border-top:1px solid #e7e5e4;font-size:12px;color:#78716c;">
                      Este é um e-mail automático da Plataforma de Assinaturas &amp; Cobrança. Não responda.
                    </td></tr>
                  </table>
                </td></tr>
              </table>
            </body>
            </html>
            """;
    }

    public static string Paragrafo(string html) => $"<p style=\"margin:0 0 12px;line-height:1.5;\">{html}</p>";

    public static string Destaque(string rotulo, string valor) =>
        $"<tr><td style=\"padding:6px 0;color:#78716c;font-size:14px;\">{WebUtility.HtmlEncode(rotulo)}</td>" +
        $"<td style=\"padding:6px 0;text-align:right;font-weight:bold;\">{WebUtility.HtmlEncode(valor)}</td></tr>";

    public static string TabelaDetalhes(IEnumerable<(string Rotulo, string Valor)> itens)
    {
        var linhas = string.Concat(itens.Select(i => Destaque(i.Rotulo, i.Valor)));
        return $"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin:16px 0;border-top:1px solid #e7e5e4;border-bottom:1px solid #e7e5e4;\">{linhas}</table>";
    }

    public static string LerString(JsonElement payload, string propriedade)
        => payload.TryGetProperty(propriedade, out var el) && el.ValueKind == JsonValueKind.String
            ? el.GetString() ?? string.Empty
            : string.Empty;

    public static string? LerStringOuNulo(JsonElement payload, string propriedade)
    {
        var valor = LerString(payload, propriedade);
        return string.IsNullOrWhiteSpace(valor) ? null : valor;
    }

    public static decimal LerDecimal(JsonElement payload, string propriedade)
        => payload.TryGetProperty(propriedade, out var el) && el.ValueKind == JsonValueKind.Number
            ? el.GetDecimal()
            : 0m;

    public static DateTime? LerData(JsonElement payload, string propriedade)
        => payload.TryGetProperty(propriedade, out var el) && el.ValueKind == JsonValueKind.String &&
           el.TryGetDateTime(out var data)
            ? data
            : null;
}
