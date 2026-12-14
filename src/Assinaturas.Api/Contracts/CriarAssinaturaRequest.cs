namespace Assinaturas.Api.Contracts;

public sealed record CriarAssinaturaRequest(
    Guid ClienteId,
    Guid PlanoId);