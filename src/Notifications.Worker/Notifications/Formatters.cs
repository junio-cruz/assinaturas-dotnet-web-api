using System.Globalization;

namespace Notifications.Worker.Notifications;

public static class Formatters
{
    private static readonly CultureInfo CulturaPtBr = new("pt-BR");

    public static string Moeda(decimal valor) => valor.ToString("C", CulturaPtBr);

    public static string Data(DateTime? dataUtc) =>
        dataUtc?.ToLocalTime().ToString("dd/MM/yyyy", CulturaPtBr) ?? "-";

    public static string DataHora(DateTime? dataUtc) =>
        dataUtc?.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CulturaPtBr) ?? "-";
}
