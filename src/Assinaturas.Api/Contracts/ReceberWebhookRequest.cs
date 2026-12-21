using System.Text.Json;

namespace Assinaturas.Api.Contracts;

public sealed record ReceberWebhookRequest(
    string IdempotencyKey,
    string TipoEvento,
    Guid CobrancaId,
    JsonElement? Payload = null);
