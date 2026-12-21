using Assinaturas.Application.UseCases.Logout;
using Assinaturas.Application.UseCases.RequestLoginCode;
using Assinaturas.Application.UseCases.VerifyLoginCode;
using Microsoft.AspNetCore.Mvc;

namespace Assinaturas.Api.Endpoints;

public sealed record RequestCodeRequest(string Email);

public sealed record VerifyCodeRequest(string Email, string Codigo);

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auth")
            .WithTags("Auth");

        group.MapPost("/request-code", async (
            [FromBody] RequestCodeRequest request,
            [FromServices] RequestLoginCodeUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecutarAsync(
                new RequestLoginCodeCommand(request.Email),
                cancellationToken);

            return Results.Accepted($"/auth/request-code/{result.EventoId}", new
            {
                eventoId = result.EventoId,
                expiraEmUtc = result.ExpiraEmUtc,
                status = "codigo_enviado"
            });
        });

        group.MapPost("/verify-code", async (
            [FromBody] VerifyCodeRequest request,
            [FromServices] VerifyLoginCodeUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecutarAsync(
                new VerifyLoginCodeCommand(request.Email, request.Codigo),
                cancellationToken);

            return Results.Ok(result);
        });

        group.MapPost("/logout", async (
            HttpContext httpContext,
            [FromServices] LogoutUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var sessaoId = httpContext.User.FindFirst("sid")?.Value;
            if (sessaoId is not null)
                await useCase.ExecutarAsync(sessaoId, cancellationToken);

            return Results.NoContent();
        }).RequireAuthorization();

        return app;
    }
}
