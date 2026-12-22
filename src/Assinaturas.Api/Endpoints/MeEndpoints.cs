using Assinaturas.Application.UseCases.CancelarAssinatura;
using Assinaturas.Application.UseCases.CriarAssinatura;
using Assinaturas.Application.UseCases.ListarCobrancas;
using Assinaturas.Application.UseCases.ListarPlanos;
using Assinaturas.Application.UseCases.ObterAssinaturaDoCliente;
using Assinaturas.Application.UseCases.PagarCobranca;
using Assinaturas.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace Assinaturas.Api.Endpoints;

/// <summary>
/// Portal do cliente: todas as rotas derivam o clienteId do claim "customerId"
/// do JWT — nunca de parâmetros do request (proteção contra IDOR/BOLA).
/// </summary>
public static class MeEndpoints
{
    private static Guid ClienteIdDoToken(HttpContext httpContext)
    {
        var claim = httpContext.User.FindFirst("customerId")?.Value;
        if (!Guid.TryParse(claim, out var clienteId))
            throw new UnauthorizedAccessException("Token sem cliente associado.");

        return clienteId;
    }

    public static IEndpointRouteBuilder MapMeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/me")
            .WithTags("Minha conta")
            .RequireAuthorization("CustomerOnly");

        group.MapGet("/planos", async (
            int? limit,
            string? cursor,
            [FromServices] ListarPlanosUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            // Catálogo para o cliente: somente planos ativos.
            var query = new ListarPlanosQuery(
                PageSize: limit ?? 20,
                Cursor: cursor,
                Ativo: true);

            var resultado = await useCase.ExecutarAsync(query, cancellationToken);
            return Results.Ok(resultado);
        });

        group.MapGet("/assinatura", async (
            HttpContext httpContext,
            [FromServices] ObterAssinaturaDoClienteUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var clienteId = ClienteIdDoToken(httpContext);
            var assinatura = await useCase.ExecutarAsync(clienteId, cancellationToken);

            return assinatura is null
                ? Results.NotFound(new { erro = "Nenhuma assinatura encontrada." })
                : Results.Ok(assinatura);
        });

        group.MapPost("/assinatura", async (
            HttpContext httpContext,
            [FromBody] MeCriarAssinaturaRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            [FromServices] CriarAssinaturaUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var clienteId = ClienteIdDoToken(httpContext);
            var result = await useCase.ExecutarAsync(
                new CriarAssinaturaCommand(clienteId, request.PlanoId, idempotencyKey),
                cancellationToken);

            return Results.Created($"/assinaturas/{result.AssinaturaId}", result);
        });

        group.MapPost("/assinatura/cancel", async (
            HttpContext httpContext,
            [FromQuery] string? motivo,
            [FromServices] ObterAssinaturaDoClienteUseCase obterUseCase,
            [FromServices] CancelarAssinaturaUseCase cancelarUseCase,
            CancellationToken cancellationToken) =>
        {
            var clienteId = ClienteIdDoToken(httpContext);
            var atual = await obterUseCase.ExecutarAsync(clienteId, cancellationToken);

            if (atual is null || atual.Status != nameof(StatusAssinatura.Ativa))
                return Results.NotFound(new { erro = "Nenhuma assinatura ativa para cancelar." });

            await cancelarUseCase.ExecutarAsync(
                new CancelarAssinaturaCommand(atual.Id, motivo),
                cancellationToken);

            return Results.NoContent();
        });

        group.MapGet("/cobrancas", async (
            HttpContext httpContext,
            int? limit,
            string? cursor,
            StatusCobranca? status,
            [FromServices] ListarCobrancasUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var clienteId = ClienteIdDoToken(httpContext);
            var query = new ListarCobrancasQuery(
                PageSize: limit ?? 20,
                Cursor: cursor,
                Status: status,
                ClienteId: clienteId);

            var resultado = await useCase.ExecutarAsync(query, cancellationToken);
            return Results.Ok(resultado);
        });

        group.MapPost("/cobrancas/{id:guid}/pagar", async (
            Guid id,
            HttpContext httpContext,
            [FromServices] PagarCobrancaUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var clienteId = ClienteIdDoToken(httpContext);
            var result = await useCase.ExecutarAsync(
                new PagarCobrancaCommand(id, clienteId),
                cancellationToken);

            return Results.Ok(result);
        });

        return app;
    }
}

public sealed record MeCriarAssinaturaRequest(Guid PlanoId);
