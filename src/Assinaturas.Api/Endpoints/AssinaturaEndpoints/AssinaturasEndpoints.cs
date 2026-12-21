using Assinaturas.Api.Contracts;
using Assinaturas.Application.UseCases.CriarAssinatura;
using Assinaturas.Application.UseCases.CancelarAssinatura;
using Assinaturas.Application.UseCases.ListarAssinaturas;
using Microsoft.AspNetCore.Mvc;


namespace Assinaturas.Api.Endpoints;

public static class AssinaturasEndpoints
{
    public static IEndpointRouteBuilder MapAssinaturasEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/assinaturas")
            .WithTags("Assinaturas")
            .RequireAuthorization();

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
        
       group.MapDelete("/{id:guid}/cancelar", async (
            Guid id,
            [FromQuery] string? motivo,
            [FromServices] CancelarAssinaturaUseCase useCase,
            CancellationToken cancellationToken) =>
            {
                if (id == Guid.Empty)
                    return Results.BadRequest(new { error = "O ID da assinatura é obrigatório e deve ser um GUID válido." });

                await useCase.ExecutarAsync(new CancelarAssinaturaCommand(id, motivo), cancellationToken);
                return Results.NoContent();
            });

        group.MapGet("/", async (
            int? limit,
            string? cursor,
            Guid? clienteId,
            [FromServices] ListarAssinaturasUseCase useCase,
            CancellationToken cancellationToken) =>
            {
                var query = new ListarAssinaturasQuery(
                    PageSize: limit ?? 20,
                    Cursor: cursor,
                    ClienteId: clienteId);

                var resultado = await useCase.ExecutarAsync(query, cancellationToken);
                return Results.Ok(resultado);
            }); 

        return app;
    }
}