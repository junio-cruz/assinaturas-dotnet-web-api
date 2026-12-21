namespace Assinaturas.Api.Contracts;

public sealed record GerarCobrancaRequest(
    Guid AssinaturaId,
    DateTime? VencimentoUtc = null,
    string? IdempotencyKey = null);
