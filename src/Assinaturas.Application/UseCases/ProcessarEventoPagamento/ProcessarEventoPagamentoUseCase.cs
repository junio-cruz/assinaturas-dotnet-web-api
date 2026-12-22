using System.Text.Json;
using Assinaturas.Application.Common.Messaging;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.ProcessarEventoPagamento;

public sealed record ProcessarEventoPagamentoCommand(Guid EventoId);

public sealed class ProcessarEventoPagamentoUseCase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IPagamentoEventoRepository _eventoRepository;
    private readonly ICobrancaRepository _cobrancaRepository;
    private readonly IAssinaturaRepository _assinaturaRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly IOutboxStore _outboxStore;

    public ProcessarEventoPagamentoUseCase(
        IPagamentoEventoRepository eventoRepository,
        ICobrancaRepository cobrancaRepository,
        IAssinaturaRepository assinaturaRepository,
        IClienteRepository clienteRepository,
        IOutboxStore outboxStore)
    {
        _eventoRepository = eventoRepository;
        _cobrancaRepository = cobrancaRepository;
        _assinaturaRepository = assinaturaRepository;
        _clienteRepository = clienteRepository;
        _outboxStore = outboxStore;
    }

    public async Task ExecutarAsync(
        ProcessarEventoPagamentoCommand command,
        CancellationToken cancellationToken = default)
    {
        var evento = await _eventoRepository.ObterPorIdAsync(command.EventoId, cancellationToken)
            ?? throw new KeyNotFoundException($"Evento de pagamento '{command.EventoId}' não encontrado.");

        if (evento.StatusProcessamento == StatusProcessamentoEvento.Processado)
            return;

        var cobranca = await _cobrancaRepository.ObterPorIdAsync(evento.CobrancaId, cancellationToken)
            ?? throw new InvalidOperationException($"Cobrança '{evento.CobrancaId}' não encontrada para o evento '{evento.Id}'.");

        switch (evento.TipoEvento)
        {
            case TipoEventoPagamento.Aprovado:
                cobranca.MarcarComoPaga(DateTime.UtcNow);
                break;
            case TipoEventoPagamento.Recusado:
                cobranca.MarcarComoRecusada();
                break;
            case TipoEventoPagamento.Estornado:
                cobranca.Estornar();
                break;
        }

        await _cobrancaRepository.AtualizarAsync(cobranca, cancellationToken);

        evento.MarcarComoProcessado();
        await _eventoRepository.AtualizarAsync(evento, cancellationToken);

        switch (evento.TipoEvento)
        {
            case TipoEventoPagamento.Aprovado:
                await EnfileirarEventoCobrancaAsync(EventosDominio.PaymentSucceeded, cobranca, cancellationToken);
                break;
            case TipoEventoPagamento.Recusado:
                await EnfileirarEventoCobrancaAsync(EventosDominio.PaymentFailed, cobranca, cancellationToken);
                break;
            case TipoEventoPagamento.Estornado:
                await EnfileirarEventoCobrancaAsync(EventosDominio.PaymentRefunded, cobranca, cancellationToken);
                break;
        }
    }

    private async Task EnfileirarEventoCobrancaAsync(
        string tipoEvento,
        Cobranca cobranca,
        CancellationToken cancellationToken)
    {
        var assinatura = await _assinaturaRepository.ObterPorIdAsync(cobranca.AssinaturaId, cancellationToken);
        var cliente = assinatura is not null
            ? await _clienteRepository.ObterPorIdAsync(assinatura.ClienteId, cancellationToken)
            : null;

        var eventoId = Guid.NewGuid();
        var mensagem = JsonSerializer.Serialize(new
        {
            eventoId,
            tipoEvento,
            cobrancaId = cobranca.Id,
            assinaturaId = cobranca.AssinaturaId,
            clienteId = cliente?.Id,
            clienteNome = cliente?.Nome,
            clienteEmail = cliente?.Email,
            valor = cobranca.Valor,
            status = cobranca.Status.ToString(),
            pagoEmUtc = cobranca.PagoEmUtc,
            vencimentoUtc = cobranca.VencimentoUtc,
            reciboNumero = cobranca.Id.ToString("N")[..12].ToUpperInvariant(),
            ocorridoEmUtc = DateTime.UtcNow
        }, JsonOptions);

        await _outboxStore.EnfileirarAsync(tipoEvento, mensagem, cancellationToken);
    }
}
