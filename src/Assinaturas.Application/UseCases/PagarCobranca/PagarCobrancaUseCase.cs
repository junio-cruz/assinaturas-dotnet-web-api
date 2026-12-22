using System.Text.Json;
using Assinaturas.Application.Common.Messaging;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.PagarCobranca;

public sealed record PagarCobrancaCommand(Guid CobrancaId, Guid ClienteId);

public sealed record PagarCobrancaResult(Guid CobrancaId, StatusCobranca Status, DateTime PagoEmUtc);

/// <summary>
/// Simula o pagamento de uma fatura pelo próprio cliente.
/// O clienteId vem SEMPRE do token JWT (ownership) — nunca do request.
/// Emite payment.succeeded na mesma transação (outbox), disparando o e-mail de recibo.
/// </summary>
public sealed class PagarCobrancaUseCase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ICobrancaRepository _cobrancaRepository;
    private readonly IAssinaturaRepository _assinaturaRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly IPlanoRepository _planoRepository;
    private readonly IOutboxStore _outboxStore;

    public PagarCobrancaUseCase(
        ICobrancaRepository cobrancaRepository,
        IAssinaturaRepository assinaturaRepository,
        IClienteRepository clienteRepository,
        IPlanoRepository planoRepository,
        IOutboxStore outboxStore)
    {
        _cobrancaRepository = cobrancaRepository;
        _assinaturaRepository = assinaturaRepository;
        _clienteRepository = clienteRepository;
        _planoRepository = planoRepository;
        _outboxStore = outboxStore;
    }

    public async Task<PagarCobrancaResult> ExecutarAsync(
        PagarCobrancaCommand command,
        CancellationToken cancellationToken = default)
    {
        var cobranca = await _cobrancaRepository.ObterPorIdAsync(command.CobrancaId, cancellationToken)
            ?? throw new KeyNotFoundException($"Cobrança '{command.CobrancaId}' não encontrada.");

        var assinatura = await _assinaturaRepository.ObterPorIdAsync(cobranca.AssinaturaId, cancellationToken)
            ?? throw new KeyNotFoundException("Assinatura da cobrança não encontrada.");

        // Ownership: cliente só paga cobrança das próprias assinaturas.
        // Responde 404 genérico para não vazar existência de cobranças alheias.
        if (assinatura.ClienteId != command.ClienteId)
            throw new KeyNotFoundException($"Cobrança '{command.CobrancaId}' não encontrada.");

        if (cobranca.Status == StatusCobranca.Paga)
        {
            return new PagarCobrancaResult(cobranca.Id, cobranca.Status, cobranca.PagoEmUtc ?? DateTime.UtcNow);
        }

        if (cobranca.Status != StatusCobranca.Pendente)
            throw new InvalidOperationException($"Não é possível pagar uma cobrança em status '{cobranca.Status}'.");

        var pagoEmUtc = DateTime.UtcNow;
        cobranca.MarcarComoPaga(pagoEmUtc);
        await _cobrancaRepository.AtualizarAsync(cobranca, cancellationToken);

        var cliente = await _clienteRepository.ObterPorIdAsync(assinatura.ClienteId, cancellationToken);
        var plano = await _planoRepository.ObterPorIdAsync(assinatura.PlanoId, cancellationToken);

        var eventoId = Guid.NewGuid();
        var mensagem = JsonSerializer.Serialize(new
        {
            eventoId,
            tipoEvento = EventosDominio.PaymentSucceeded,
            cobrancaId = cobranca.Id,
            assinaturaId = cobranca.AssinaturaId,
            clienteId = cliente?.Id,
            clienteNome = cliente?.Nome,
            clienteEmail = cliente?.Email,
            valor = cobranca.Valor,
            status = cobranca.Status.ToString(),
            pagoEmUtc,
            vencimentoUtc = cobranca.VencimentoUtc,
            planoNome = plano?.Nome,
            reciboNumero = cobranca.Id.ToString("N")[..12].ToUpperInvariant(),
            origem = "customer_portal"
        }, JsonOptions);

        await _outboxStore.EnfileirarAsync(EventosDominio.PaymentSucceeded, mensagem, cancellationToken);

        return new PagarCobrancaResult(cobranca.Id, cobranca.Status, pagoEmUtc);
    }
}
