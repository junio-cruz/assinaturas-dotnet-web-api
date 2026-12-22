using Assinaturas.Application.Common.Messaging;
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

        public Task AdicionarAsync(Plano plano, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<bool> ExisteNomeAsync(string nome, CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task<(IReadOnlyList<Plano> Items, string? NextCursor)> ListarPaginadoAsync(
            int pageSize,
            string? cursor = null,
            string? nome = null,
            bool? ativo = null,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<Plano>, string?)>(([], null));
    }

    private sealed class FakeClienteRepository(Cliente? cliente) : IClienteRepository
    {
        public Task AdicionarAsync(Cliente cliente, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<Cliente?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(cliente?.Id == id ? cliente : null);

        public Task<Cliente?> ObterPorEmailAsync(string email, CancellationToken cancellationToken = default)
            => Task.FromResult<Cliente?>(null);

        public Task<(IReadOnlyList<Cliente> Items, string? NextCursor)> ListarPaginadoAsync(
            int pageSize,
            string? cursor = null,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<Cliente>, string?)>(([], null));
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

    private sealed class FakeCobrancaRepository : ICobrancaRepository
    {
        public readonly List<Cobranca> Salvas = [];

        public Task AdicionarAsync(Cobranca cobranca, CancellationToken cancellationToken = default)
        {
            Salvas.Add(cobranca);
            return Task.CompletedTask;
        }

        public Task<Cobranca?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult<Cobranca?>(null);

        public Task<Cobranca?> ObterPorIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
            => Task.FromResult<Cobranca?>(null);

        public Task AtualizarAsync(Cobranca cobranca, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<(IReadOnlyList<Cobranca> Items, string? NextCursor)> ListarPaginadoAsync(
            int pageSize,
            string? cursor = null,
            StatusCobranca? status = null,
            Guid? assinaturaId = null,
            Guid? clienteId = null,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<Cobranca>, string?)>(([], null));
    }

    private sealed class FakeOutboxStore : IOutboxStore
    {
        public readonly List<(string TipoEvento, string ConteudoJson)> Mensagens = [];

        public Task EnfileirarAsync(
            string tipoEvento,
            string conteudoJson,
            CancellationToken cancellationToken = default)
        {
            Mensagens.Add((tipoEvento, conteudoJson));
            return Task.CompletedTask;
        }

        public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private static (CriarAssinaturaUseCase UseCase, FakeAssinaturaRepository Assinaturas, FakeCobrancaRepository Cobrancas, FakeOutboxStore Outbox)
        CriarUseCase(Plano plano, Cliente? cliente = null)
    {
        var clienteId = cliente?.Id ?? Guid.NewGuid();
        cliente ??= new Cliente(clienteId, "Cliente Teste", "cliente@teste.com", null, DateTime.UtcNow);

        var assinaturas = new FakeAssinaturaRepository();
        var cobrancas = new FakeCobrancaRepository();
        var outbox = new FakeOutboxStore();
        var useCase = new CriarAssinaturaUseCase(
            new FakePlanoRepository(plano),
            new FakeClienteRepository(cliente),
            assinaturas,
            cobrancas,
            outbox);

        return (useCase, assinaturas, cobrancas, outbox);
    }

    [Fact]
    public async Task Deve_criar_assinatura_quando_plano_estiver_ativo()
    {
        var plano = new Plano(Guid.NewGuid(), "Starter", 99.00m, ativo: true);
        var cliente = new Cliente(Guid.NewGuid(), "Cliente Teste", "cliente@teste.com", null, DateTime.UtcNow);
        var (useCase, assinaturaRepo, cobrancaRepo, outbox) = CriarUseCase(plano, cliente);

        var resultado = await useCase.ExecutarAsync(
            new CriarAssinaturaCommand(cliente.Id, plano.Id));

        Assert.Equal(StatusAssinatura.Ativa, resultado.Status);
        Assert.Single(assinaturaRepo.Salvas);
        Assert.Single(cobrancaRepo.Salvas);
        Assert.Equal(resultado.PrimeiraCobrancaId, cobrancaRepo.Salvas[0].Id);
        Assert.Single(outbox.Mensagens);
        Assert.Equal(EventosDominio.SubscriptionCreated, outbox.Mensagens[0].TipoEvento);
    }

    [Fact]
    public async Task Nao_deve_emitir_evento_quando_plano_estiver_inativo()
    {
        var plano = new Plano(Guid.NewGuid(), "Legado", 79.00m, ativo: false);
        var (useCase, assinaturaRepo, cobrancaRepo, outbox) = CriarUseCase(plano);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            useCase.ExecutarAsync(new CriarAssinaturaCommand(Guid.NewGuid(), plano.Id)));

        Assert.Empty(assinaturaRepo.Salvas);
        Assert.Empty(cobrancaRepo.Salvas);
        Assert.Empty(outbox.Mensagens);
    }
}
