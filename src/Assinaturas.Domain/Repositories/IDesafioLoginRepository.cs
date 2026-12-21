using Assinaturas.Domain.Entities;

namespace Assinaturas.Domain.Repositories;

public interface IDesafioLoginRepository
{
    Task AdicionarAsync(DesafioLogin desafio, CancellationToken cancellationToken = default);
    Task<DesafioLogin?> ObterAtivoMaisRecenteAsync(string email, CancellationToken cancellationToken = default);
    Task AtualizarAsync(DesafioLogin desafio, CancellationToken cancellationToken = default);
    Task RevogarAtivosDoEmailAsync(string email, DateTime revogadoEmUtc, CancellationToken cancellationToken = default);
}
