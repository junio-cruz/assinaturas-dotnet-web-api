using Assinaturas.Api.Contracts;
using Assinaturas.Application.UseCases.EstornarCobranca;
using Assinaturas.Application.UseCases.GerarCobranca;
using Assinaturas.Application.UseCases.ListarCobrancas;
using Assinaturas.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace Assinaturas.Api.Endpoints;

public static class CobrancasEndpoints
{
    public static IEndpointRouteBuilder MapCobrancasEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/cobrancas")
            .WithTags("Cobranças")
            .RequireAuthorization("AdminOnly");

        group.MapPost("/", async (
            [FromBody] GerarCobrancaRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKeyHeader,
            [FromServices] GerarCobrancaUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var command = new GerarCobrancaCommand(
                request.AssinaturaId,
                request.VencimentoUtc,
                idempotencyKeyHeader ?? request.IdempotencyKey);

            var result = await useCase.ExecutarAsync(command, cancellationToken);

            return Results.Created($"/cobrancas/{result.Id}", result);
        });

        group.MapGet("/", async (
            int? limit,
            string? cursor,
            StatusCobranca? status,
            Guid? assinaturaId,
            [FromServices] ListarCobrancasUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var query = new ListarCobrancasQuery(
                PageSize: limit ?? 20,
                Cursor: cursor,
                Status: status,
                AssinaturaId: assinaturaId);

            var resultado = await useCase.ExecutarAsync(query, cancellationToken);
            return Results.Ok(resultado);
        });

        group.MapPost("/{id:guid}/estornar", async (
            Guid id,
            [FromQuery] string? motivo,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            [FromServices] EstornarCobrancaUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecutarAsync(
                new EstornarCobrancaCommand(id, motivo),
                cancellationToken);

            return Results.Ok(result);
        });

        return app;
    }
}
