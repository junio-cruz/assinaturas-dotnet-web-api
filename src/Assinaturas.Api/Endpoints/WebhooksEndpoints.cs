using System.Text.Json;
using Assinaturas.Api.Contracts;
using Assinaturas.Application.UseCases.ReceberWebhookPagamento;
using Microsoft.AspNetCore.Mvc;

namespace Assinaturas.Api.Endpoints;

public static class WebhooksEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static IEndpointRouteBuilder MapWebhooksEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/webhooks")
            .WithTags("Webhooks");

        group.MapPost("/pagamentos", async (
            [FromBody] ReceberWebhookRequest request,
            [FromServices] ReceberWebhookPagamentoUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var payloadJson = request.Payload is { } payload
                ? JsonSerializer.Serialize(payload, JsonOptions)
                : "{}";

            var command = new ReceberWebhookPagamentoCommand(
                request.IdempotencyKey,
                request.TipoEvento,
                request.CobrancaId,
                payloadJson);

            var result = await useCase.ExecutarAsync(command, cancellationToken);

            return result.JaProcessado
                ? Results.Ok(new { eventoId = result.EventoId, status = "duplicado" })
                : Results.Accepted($"/webhooks/pagamentos/{result.EventoId}", new { eventoId = result.EventoId, status = "recebido" });
        });

        return app;
    }
}
