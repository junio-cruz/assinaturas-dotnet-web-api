using System.Security.Cryptography;
using System.Text;

namespace Assinaturas.Application.Common.Auth;

public static class CodigoLoginHasher
{
    public static string Hash(string email, string codigo)
    {
        var normalizado = $"{email.Trim().ToLowerInvariant()}:{codigo.Trim()}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalizado));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
