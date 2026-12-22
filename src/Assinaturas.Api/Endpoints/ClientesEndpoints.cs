using System.Text.Json;
using Assinaturas.Api.Contracts;
using Assinaturas.Application.UseCases.CriarCliente;
using Assinaturas.Application.UseCases.ListarClientes;
using Microsoft.AspNetCore.Mvc;

namespace Assinaturas.Api.Endpoints;

public static class ClientesEndpoints
{
    public static IEndpointRouteBuilder MapClientesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/clientes")
            .WithTags("Clientes")
            .RequireAuthorization("AdminOnly");

        group.MapPost("/", async (
            [FromBody] CriarClienteRequest request,
            [FromServices] CriarClienteUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var command = new CriarClienteCommand(request.Nome, request.Email, request.Documento);
            var result = await useCase.ExecutarAsync(command, cancellationToken);

            return Results.Created($"/clientes/{result.Id}", result);
        });

        group.MapGet("/", async (
            int? limit,
            string? cursor,
            [FromServices] ListarClientesUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var query = new ListarClientesQuery(
                PageSize: limit ?? 20,
                Cursor: cursor);

            var resultado = await useCase.ExecutarAsync(query, cancellationToken);
            return Results.Ok(resultado);
        });

        return app;
    }
}
