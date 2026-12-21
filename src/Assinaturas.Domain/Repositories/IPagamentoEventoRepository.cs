using Assinaturas.Domain.Entities;

namespace Assinaturas.Domain.Repositories;

public interface IPagamentoEventoRepository
{
    Task AdicionarAsync(PagamentoEvento evento, CancellationToken cancellationToken = default);
    Task<PagamentoEvento?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagamentoEvento?> ObterPorIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);
    Task AtualizarAsync(PagamentoEvento evento, CancellationToken cancellationToken = default);
}
