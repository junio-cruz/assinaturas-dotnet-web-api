using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Infrastructure.Repositories;

public sealed class InMemoryPlanoRepository : IPlanoRepository
{
    private static readonly Dictionary<Guid, Plano> Planos = new();

    static InMemoryPlanoRepository()
    {
        var planoInicial = new Plano(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "Pro Mensal",
            199.90m,
            ativo: true);

        Planos[planoInicial.Id] = planoInicial;
    }

    public Task<Plano?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Planos.TryGetValue(id, out var plano);
        return Task.FromResult(plano);
    }
}