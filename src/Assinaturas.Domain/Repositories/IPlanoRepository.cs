using Assinaturas.Domain.Entities;

namespace Assinaturas.Domain.Repositories;

public interface IPlanoRepository
{
    Task<Plano?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
}