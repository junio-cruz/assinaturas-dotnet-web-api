using System.Text.Json;
using Assinaturas.Application.Common.Messaging;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.CriarAssinatura;

public sealed class CriarAssinaturaUseCase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IPlanoRepository _planoRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly IAssinaturaRepository _assinaturaRepository;
    private readonly ICobrancaRepository _cobrancaRepository;
    private readonly IOutboxStore _outboxStore;

    public CriarAssinaturaUseCase(
        IPlanoRepository planoRepository,
        IClienteRepository clienteRepository,
        IAssinaturaRepository assinaturaRepository,
        ICobrancaRepository cobrancaRepository,
        IOutboxStore outboxStore)
    {
        _planoRepository = planoRepository;
        _clienteRepository = clienteRepository;
        _assinaturaRepository = assinaturaRepository;
        _cobrancaRepository = cobrancaRepository;
        _outboxStore = outboxStore;
    }

    public async Task<CriarAssinaturaResult> ExecutarAsync(
        CriarAssinaturaCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(command.IdempotencyKey))
        {
            var existente = await _assinaturaRepository.ObterPorIdempotencyKeyAsync(
                command.IdempotencyKey,
                cancellationToken);

            if (existente is not null)
            {
                return new CriarAssinaturaResult(
                    existente.Id,
                    existente.ClienteId,
                    existente.PlanoId,
                    existente.Status,
                    existente.DataInicioUtc);
            }
        }

        var plano = await _planoRepository.ObterPorIdAsync(command.PlanoId, cancellationToken)
            ?? throw new KeyNotFoundException("Plano não encontrado.");

        if (!plano.Ativo)
            throw new InvalidOperationException("Não é possível assinar um plano inativo.");

        var cliente = await _clienteRepository.ObterPorIdAsync(command.ClienteId, cancellationToken)
            ?? throw new KeyNotFoundException("Cliente não encontrado.");

        var assinatura = new Assinatura(
            Guid.NewGuid(),
            command.ClienteId,
            plano.Id,
            DateTime.UtcNow,
            command.IdempotencyKey);

        await _assinaturaRepository.AdicionarAsync(assinatura, cancellationToken);

        // Toda assinatura nova já nasce com a primeira cobrança (vencimento = +1 mês,
        // alinhado ao "próxima cobrança" comunicado no e-mail de boas-vindas).
        var cobranca = new Cobranca(
            Guid.NewGuid(),
            assinatura.Id,
            plano.PrecoMensal,
            assinatura.DataInicioUtc.AddMonths(1),
            idempotencyKey: $"cobranca:{assinatura.Id}");

        await _cobrancaRepository.AdicionarAsync(cobranca, cancellationToken);

        var eventoId = Guid.NewGuid();
        var mensagem = JsonSerializer.Serialize(new
        {
            eventoId,
            tipoEvento = EventosDominio.SubscriptionCreated,
            assinaturaId = assinatura.Id,
            clienteId = cliente.Id,
            clienteNome = cliente.Nome,
            clienteEmail = cliente.Email,
            planoId = plano.Id,
            planoNome = plano.Nome,
            valorMensal = plano.PrecoMensal,
            inicioUtc = assinatura.DataInicioUtc,
            proximaCobrancaUtc = cobranca.VencimentoUtc,
            cobrancaId = cobranca.Id
        }, JsonOptions);

        await _outboxStore.EnfileirarAsync(EventosDominio.SubscriptionCreated, mensagem, cancellationToken);

        return new CriarAssinaturaResult(
            assinatura.Id,
            assinatura.ClienteId,
            assinatura.PlanoId,
            assinatura.Status,
            assinatura.DataInicioUtc,
            cobranca.Id);
    }
}
