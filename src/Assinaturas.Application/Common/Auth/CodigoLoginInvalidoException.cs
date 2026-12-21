namespace Assinaturas.Application.Common.Auth;

public sealed class CodigoLoginInvalidoException : Exception
{
    public CodigoLoginInvalidoException(string mensagem) : base(mensagem)
    {
    }
}
