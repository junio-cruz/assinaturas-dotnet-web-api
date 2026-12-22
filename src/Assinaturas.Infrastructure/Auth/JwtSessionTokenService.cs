using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Assinaturas.Application.Common.Auth;
using Assinaturas.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Assinaturas.Infrastructure.Auth;

public sealed class JwtSessionTokenService(IConfiguration configuration) : ISessaoTokenService
{
    private const string ClaimSessionId = "sid";

    public TokenEmitido GerarToken(SessaoAuth sessao, Usuario? usuario = null)
    {
        var key = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key não configurada.");
        var issuer = configuration["Jwt:Issuer"] ?? "assinaturas-api";
        var audience = configuration["Jwt:Audience"] ?? "assinaturas-painel";

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario?.Id.ToString() ?? sessao.Email),
            new(JwtRegisteredClaimNames.Email, sessao.Email),
            new("sid", sessao.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (usuario is not null)
        {
            claims.Add(new Claim("role", usuario.Role.ToString()));
            if (usuario.ClienteId is { } clienteId)
                claims.Add(new Claim("customerId", clienteId.ToString()));
        }

        var expiraEmUtc = sessao.ExpiraEmUtc;
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiraEmUtc,
            signingCredentials: credentials);

        return new TokenEmitido(
            new JwtSecurityTokenHandler().WriteToken(token),
            expiraEmUtc);
    }
}
