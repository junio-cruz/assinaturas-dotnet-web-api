namespace Assinaturas.Api.Contracts;

public sealed record CriarClienteRequest(
    string Nome,
    string Email,
    string? Documento = null);
