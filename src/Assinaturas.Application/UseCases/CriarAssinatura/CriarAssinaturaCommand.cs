namespace Assinaturas.Application.UseCases.CriarAssinatura;

public sealed record CriarAssinaturaCommand(
    Guid ClienteId,
    Guid PlanoId,
    string? IdempotencyKey = null);
