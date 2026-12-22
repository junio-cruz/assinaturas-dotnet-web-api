using Assinaturas.Api.Contracts;
using Assinaturas.Application.UseCases.CriarAssinatura;
using Assinaturas.Application.UseCases.CancelarAssinatura;
using Assinaturas.Application.UseCases.ListarAssinaturas;
using Assinaturas.Application.UseCases.ObterAssinatura;
using Microsoft.AspNetCore.Mvc;


namespace Assinaturas.Api.Endpoints;

public static class AssinaturasEndpoints
{
    public static IEndpointRouteBuilder MapAssinaturasEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/assinaturas")
            .WithTags("Assinaturas")
            .RequireAuthorization("AdminOnly");

        group.MapPost("/", async (
            [FromBody] CriarAssinaturaRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            [FromServices] CriarAssinaturaUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var command = new CriarAssinaturaCommand(request.ClienteId, request.PlanoId, idempotencyKey);
            var result = await useCase.ExecutarAsync(command, cancellationToken);

            return Results.Created($"/assinaturas/{result.AssinaturaId}", result);
        });

        group.MapGet("/{id:guid}", async (
            Guid id,
            [FromServices] ObterAssinaturaUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var resultado = await useCase.ExecutarAsync(id, cancellationToken);
            return Results.Ok(resultado);
        });

        group.MapDelete("/{id:guid}/cancelar", async (
            Guid id,
            [FromQuery] string? motivo,
            [FromServices] CancelarAssinaturaUseCase useCase,
            CancellationToken cancellationToken) =>
            {
                await useCase.ExecutarAsync(new CancelarAssinaturaCommand(id, motivo), cancellationToken);
                return Results.NoContent();
            });

        // Alias REST para o agente: POST /assinaturas/{id}/cancel (idempotente).
        group.MapPost("/{id:guid}/cancel", async (
            Guid id,
            [FromQuery] string? motivo,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            [FromServices] CancelarAssinaturaUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            await useCase.ExecutarAsync(new CancelarAssinaturaCommand(id, motivo), cancellationToken);
            return Results.NoContent();
        });

        group.MapGet("/", async (
            int? limit,
            string? cursor,
            Guid? clienteId,
            string? email,
            [FromServices] ListarAssinaturasUseCase useCase,
            CancellationToken cancellationToken) =>
            {
                var query = new ListarAssinaturasQuery(
                    PageSize: limit ?? 20,
                    Cursor: cursor,
                    ClienteId: clienteId,
                    Email: email);

                var resultado = await useCase.ExecutarAsync(query, cancellationToken);
                return Results.Ok(resultado);
            });

        return app;
    }
}
