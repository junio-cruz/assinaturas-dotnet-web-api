using Assinaturas.Application.UseCases.CriarAssinatura;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.UnitTests;

public class CriarAssinaturaUseCaseTests
{
    private sealed class FakePlanoRepository(Plano? plano) : IPlanoRepository
    {
        public Task<Plano?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(plano);

        public Task<(IReadOnlyList<Plano> Items, string? NextCursor)> ListarPaginadoAsync(
            int pageSize,
            string? cursor = null,
            string? nome = null,
            bool? ativo = null,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<Plano>, string?)>(([], null));
    }

    private sealed class FakeAssinaturaRepository : IAssinaturaRepository
    {
        public readonly List<Assinatura> Salvas = [];

        public Task AdicionarAsync(Assinatura assinatura, CancellationToken cancellationToken = default)
        {
            Salvas.Add(assinatura);
            return Task.CompletedTask;
        }

        public Task AtualizarAsync(Assinatura assinatura, CancellationToken cancellationToken = default)
        {
            Salvas.Add(assinatura);
            return Task.CompletedTask;
        }

        public Task<Assinatura?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Assinatura?>(null);
        }

        public Task<Assinatura?> ObterPorIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Assinatura?>(null);
        }

        public Task<(IReadOnlyList<Assinatura> Items, string? NextCursor)> ListarPaginadoAsync(
            int pageSize,
            string? cursor = null,
            Guid? clienteId = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<(IReadOnlyList<Assinatura>, string?)>((Salvas, null));
        }
    }

    [Fact]
    public async Task Deve_criar_assinatura_quando_plano_estiver_ativo()
    {
        var plano = new Plano(Guid.NewGuid(), "Starter", 99.00m, ativo: true);
        var planoRepo = new FakePlanoRepository(plano);
        var assinaturaRepo = new FakeAssinaturaRepository();
        var useCase = new CriarAssinaturaUseCase(planoRepo, assinaturaRepo);

        var resultado = await useCase.ExecutarAsync(
            new CriarAssinaturaCommand(Guid.NewGuid(), plano.Id));

        Assert.Equal(StatusAssinatura.Ativa, resultado.Status);
        Assert.Single(assinaturaRepo.Salvas);
    }

    [Fact]
    public async Task Deve_falhar_quando_plano_estiver_inativo()
    {
        var plano = new Plano(Guid.NewGuid(), "Legado", 79.00m, ativo: false);
        var planoRepo = new FakePlanoRepository(plano);
        var assinaturaRepo = new FakeAssinaturaRepository();
        var useCase = new CriarAssinaturaUseCase(planoRepo, assinaturaRepo);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            useCase.ExecutarAsync(new CriarAssinaturaCommand(Guid.NewGuid(), plano.Id)));

        Assert.Empty(assinaturaRepo.Salvas);
    }
}