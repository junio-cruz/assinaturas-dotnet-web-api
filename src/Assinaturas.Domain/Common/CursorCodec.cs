namespace Assinaturas.Domain.Common;

public static class CursorCodec
{
    public static string Encode(string key, Guid id)
    {
        var raw = $"{key}|{id:N}";
        return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(raw))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public static bool TryDecode(string? cursor, out string? key, out Guid id)
    {
        key = null;
        id = Guid.Empty;

        if (string.IsNullOrWhiteSpace(cursor))
            return false;

        try
        {
            var base64 = cursor.Replace('-', '+').Replace('_', '/');
            switch (base64.Length % 4)
            {
                case 2: base64 += "=="; break;
                case 3: base64 += "="; break;
            }

            var raw = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(base64));
            var parts = raw.Split('|', 2);
            if (parts.Length != 2 || !Guid.TryParse(parts[1], out id))
                return false;

            key = parts[0];
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
