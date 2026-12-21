using System.Text.Json;
using Assinaturas.Application.Common.Messaging;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.EstornarCobranca;

public sealed record EstornarCobrancaCommand(Guid CobrancaId, string? Motivo = null);

public sealed record EstornarCobrancaResult(Guid CobrancaId, StatusCobranca Status);

public sealed class EstornarCobrancaUseCase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ICobrancaRepository _cobrancaRepository;
    private readonly IAssinaturaRepository _assinaturaRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly IOutboxStore _outboxStore;

    public EstornarCobrancaUseCase(
        ICobrancaRepository cobrancaRepository,
        IAssinaturaRepository assinaturaRepository,
        IClienteRepository clienteRepository,
        IOutboxStore outboxStore)
    {
        _cobrancaRepository = cobrancaRepository;
        _assinaturaRepository = assinaturaRepository;
        _clienteRepository = clienteRepository;
        _outboxStore = outboxStore;
    }

    public async Task<EstornarCobrancaResult> ExecutarAsync(
        EstornarCobrancaCommand command,
        CancellationToken cancellationToken = default)
    {
        var cobranca = await _cobrancaRepository.ObterPorIdAsync(command.CobrancaId, cancellationToken)
            ?? throw new KeyNotFoundException($"Cobrança '{command.CobrancaId}' não encontrada.");

        // Idempotente: estorno repetido retorna o estado atual sem erro.
        if (cobranca.Status == StatusCobranca.Estornada)
            return new EstornarCobrancaResult(cobranca.Id, cobranca.Status);

        cobranca.Estornar();

        await _cobrancaRepository.AtualizarAsync(cobranca, cancellationToken);

        var assinatura = await _assinaturaRepository.ObterPorIdAsync(cobranca.AssinaturaId, cancellationToken);
        var cliente = assinatura is not null
            ? await _clienteRepository.ObterPorIdAsync(assinatura.ClienteId, cancellationToken)
            : null;

        var eventoId = Guid.NewGuid();
        var mensagem = JsonSerializer.Serialize(new
        {
            eventoId,
            tipoEvento = EventosDominio.PaymentRefunded,
            cobrancaId = cobranca.Id,
            assinaturaId = cobranca.AssinaturaId,
            clienteId = cliente?.Id,
            clienteNome = cliente?.Nome,
            clienteEmail = cliente?.Email,
            valor = cobranca.Valor,
            estornadoEmUtc = DateTime.UtcNow,
            motivo = string.IsNullOrWhiteSpace(command.Motivo) ? null : command.Motivo.Trim()
        }, JsonOptions);

        await _outboxStore.EnfileirarAsync(EventosDominio.PaymentRefunded, mensagem, cancellationToken);

        return new EstornarCobrancaResult(cobranca.Id, cobranca.Status);
    }
}
