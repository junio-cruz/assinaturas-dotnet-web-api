using Assinaturas.Application.Common;
using Assinaturas.Application.Common.Auth;
using Microsoft.AspNetCore.Diagnostics;

namespace Assinaturas.Api.Middlewares;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, mensagem) = exception switch
        {
            KeyNotFoundException => (StatusCodes.Status404NotFound, exception.Message),
            ArgumentException => (StatusCodes.Status400BadRequest, exception.Message),
            InvalidOperationException => (StatusCodes.Status400BadRequest, exception.Message),
            IdempotencyConflictException => (StatusCodes.Status409Conflict, exception.Message),
            CodigoLoginInvalidoException => (StatusCodes.Status401Unauthorized, exception.Message),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno inesperado.")
        };

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(new { erro = mensagem }, cancellationToken);

        return true;
    }
}