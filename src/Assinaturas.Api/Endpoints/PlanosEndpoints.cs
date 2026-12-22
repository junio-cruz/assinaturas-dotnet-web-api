using Assinaturas.Application.UseCases.CriarPlano;
using Assinaturas.Application.UseCases.ListarPlanos;
using Microsoft.AspNetCore.Mvc;

namespace Assinaturas.Api.Endpoints;

public static class PlanosEndpoints
{
    public static IEndpointRouteBuilder MapPlanosEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/planos")
            .WithTags("Planos")
            .RequireAuthorization("AdminOnly");

        group.MapGet("/", async (
            int? limit,
            string? cursor,
            string? nome,
            bool? ativo,
            [FromServices] ListarPlanosUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var query = new ListarPlanosQuery(
                PageSize: limit ?? 20,
                Cursor: cursor,
                Nome: nome,
                Ativo: ativo);

            var resultado = await useCase.ExecutarAsync(query, cancellationToken);
            return Results.Ok(resultado);
        });

        group.MapPost("/", async (
            CriarPlanoRequest request,
            [FromServices] CriarPlanoUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var command = new CriarPlanoCommand(request.Nome, request.PrecoMensal, request.Ativo ?? true);
            var plano = await useCase.ExecutarAsync(command, cancellationToken);
            return Results.Created($"/planos/{plano.Id}", plano);
        });

        return app;
    }
}

public sealed record CriarPlanoRequest(string Nome, decimal PrecoMensal, bool? Ativo);
