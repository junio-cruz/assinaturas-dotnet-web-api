using Assinaturas.Application.UseCases.EmitirCodigoLogin;
using Microsoft.AspNetCore.Mvc;

namespace Assinaturas.Api.Endpoints;

public sealed record LoginCodeRequest(string Email);

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auth")
            .WithTags("Auth");

        group.MapPost("/login-code", async (
            [FromBody] LoginCodeRequest request,
            [FromServices] EmitirCodigoLoginUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecutarAsync(
                new EmitirCodigoLoginCommand(request.Email),
                cancellationToken);

            return Results.Accepted($"/auth/login-code/{result.EventoId}", new
            {
                eventoId = result.EventoId,
                expiraEmUtc = result.ExpiraEmUtc,
                status = "codigo_enviado"
            });
        });

        return app;
    }
}
