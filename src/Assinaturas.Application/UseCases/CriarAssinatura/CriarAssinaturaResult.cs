using Assinaturas.Domain.Entities;

namespace Assinaturas.Application.UseCases.CriarAssinatura;

public sealed record CriarAssinaturaResult(
    Guid AssinaturaId,
    Guid ClienteId,
    Guid PlanoId,
    StatusAssinatura Status,
    DateTime DataInicioUtc,
    Guid? PrimeiraCobrancaId = null);
