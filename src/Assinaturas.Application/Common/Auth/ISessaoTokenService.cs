using Assinaturas.Domain.Entities;

namespace Assinaturas.Application.Common.Auth;

public sealed record TokenEmitido(string Token, DateTime ExpiraEmUtc);

public interface ISessaoTokenService
{
    TokenEmitido GerarToken(SessaoAuth sessao, Usuario? usuario = null);
}
