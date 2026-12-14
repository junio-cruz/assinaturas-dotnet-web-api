using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Infrastructure.Repositories;

public sealed class InMemoryAssinaturaRepository : IAssinaturaRepository
{
    private static readonly List<Assinatura> Assinaturas = [];

    public Task AdicionarAsync(Assinatura assinatura, CancellationToken cancellationToken = default)
    {
        Assinaturas.Add(assinatura);
        return Task.CompletedTask;
    }

    public Task<Assinatura?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Assinatura?>(Assinaturas.FirstOrDefault(a => a.Id == id));
    }

    public Task AtualizarAsync(Assinatura assinatura, CancellationToken cancellationToken = default)
    {
        var index = Assinaturas.FindIndex(a => a.Id == assinatura.Id);
        if (index >= 0)
        {
            Assinaturas[index] = assinatura;
        }
        return Task.CompletedTask;
    }

    public Task<(IReadOnlyList<Assinatura> Items, int TotalCount)> ListarPaginadoAsync(
        int page,
        int pageSize,
        Guid? clienteId = null,
        CancellationToken cancellationToken = default)
    {
        var query = Assinaturas.AsQueryable();
        
        if (clienteId.HasValue)
        {
            query = query.Where(a => a.ClienteId == clienteId.Value);
        }

        var totalCount = query.Count();
        var items = query
            .OrderBy(a => a.DataInicioUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Task.FromResult<(IReadOnlyList<Assinatura> Items, int TotalCount)>((items, totalCount));
    }
}
