using Assinaturas.Domain.Entities;

namespace Assinaturas.Domain.Repositories;

public interface ISessaoAuthRepository
{
    Task AdicionarAsync(SessaoAuth sessao, CancellationToken cancellationToken = default);
    Task<SessaoAuth?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AtualizarAsync(SessaoAuth sessao, CancellationToken cancellationToken = default);
}
