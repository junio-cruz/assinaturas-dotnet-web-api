using Assinaturas.Application.Common.Messaging;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.GerarCobranca;

public sealed record GerarCobrancaCommand(
    Guid AssinaturaId,
    DateTime? VencimentoUtc = null,
    string? IdempotencyKey = null);

public sealed record GerarCobrancaResult(
    Guid Id,
    Guid AssinaturaId,
    decimal Valor,
    StatusCobranca Status,
    DateTime VencimentoUtc);

public sealed class GerarCobrancaUseCase
{
    private readonly IAssinaturaRepository _assinaturaRepository;
    private readonly IPlanoRepository _planoRepository;
    private readonly ICobrancaRepository _cobrancaRepository;
    private readonly IOutboxStore _outboxStore;

    public GerarCobrancaUseCase(
        IAssinaturaRepository assinaturaRepository,
        IPlanoRepository planoRepository,
        ICobrancaRepository cobrancaRepository,
        IOutboxStore outboxStore)
    {
        _assinaturaRepository = assinaturaRepository;
        _planoRepository = planoRepository;
        _cobrancaRepository = cobrancaRepository;
        _outboxStore = outboxStore;
    }

    public async Task<GerarCobrancaResult> ExecutarAsync(
        GerarCobrancaCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(command.IdempotencyKey))
        {
            var existente = await _cobrancaRepository.ObterPorIdempotencyKeyAsync(
                command.IdempotencyKey,
                cancellationToken);

            if (existente is not null)
            {
                return new GerarCobrancaResult(
                    existente.Id,
                    existente.AssinaturaId,
                    existente.Valor,
                    existente.Status,
                    existente.VencimentoUtc);
            }
        }

        var assinatura = await _assinaturaRepository.ObterPorIdAsync(command.AssinaturaId, cancellationToken)
            ?? throw new KeyNotFoundException($"Assinatura '{command.AssinaturaId}' não encontrada.");

        if (assinatura.Status != StatusAssinatura.Ativa)
            throw new InvalidOperationException("Só é possível gerar cobrança para assinatura ativa.");

        var plano = await _planoRepository.ObterPorIdAsync(assinatura.PlanoId, cancellationToken)
            ?? throw new KeyNotFoundException("Plano da assinatura não encontrado.");

        var cobranca = new Cobranca(
            Guid.NewGuid(),
            assinatura.Id,
            plano.PrecoMensal,
            command.VencimentoUtc ?? DateTime.UtcNow.AddDays(30),
            command.IdempotencyKey);

        await _cobrancaRepository.AdicionarAsync(cobranca, cancellationToken);
        await _outboxStore.SalvarAlteracoesAsync(cancellationToken);

        return new GerarCobrancaResult(
            cobranca.Id,
            cobranca.AssinaturaId,
            cobranca.Valor,
            cobranca.Status,
            cobranca.VencimentoUtc);
    }
}
