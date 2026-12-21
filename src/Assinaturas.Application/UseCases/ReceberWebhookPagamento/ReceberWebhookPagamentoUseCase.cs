using System.Text.Json;
using Assinaturas.Application.Common.Messaging;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.ReceberWebhookPagamento;

public sealed record ReceberWebhookPagamentoCommand(
    string IdempotencyKey,
    string TipoEvento,
    Guid CobrancaId,
    string PayloadJson);

public sealed record ReceberWebhookPagamentoResult(
    Guid EventoId,
    bool JaProcessado);

public sealed class ReceberWebhookPagamentoUseCase
{
    public const string TipoEventoFila = "pagamento.evento.recebido";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IPagamentoEventoRepository _eventoRepository;
    private readonly IOutboxStore _outboxStore;

    public ReceberWebhookPagamentoUseCase(
        IPagamentoEventoRepository eventoRepository,
        IOutboxStore outboxStore)
    {
        _eventoRepository = eventoRepository;
        _outboxStore = outboxStore;
    }

    public async Task<ReceberWebhookPagamentoResult> ExecutarAsync(
        ReceberWebhookPagamentoCommand command,
        CancellationToken cancellationToken = default)
    {
        var existente = await _eventoRepository.ObterPorIdempotencyKeyAsync(
            command.IdempotencyKey,
            cancellationToken);

        if (existente is not null)
            return new ReceberWebhookPagamentoResult(existente.Id, JaProcessado: true);

        if (!Enum.TryParse<TipoEventoPagamento>(command.TipoEvento, ignoreCase: true, out var tipoEvento))
            throw new ArgumentException($"Tipo de evento inválido: '{command.TipoEvento}'. Valores aceitos: Aprovado, Recusado, Estornado.");

        var evento = new PagamentoEvento(
            Guid.NewGuid(),
            command.IdempotencyKey,
            tipoEvento,
            command.CobrancaId,
            command.PayloadJson,
            DateTime.UtcNow);

        // AdicionarAsync apenas registra a entidade no change tracker.
        // O SaveChanges acontece dentro de EnfileirarAsync, persistindo
        // evento + mensagem de outbox na mesma transação.
        await _eventoRepository.AdicionarAsync(evento, cancellationToken);

        var mensagem = JsonSerializer.Serialize(new { eventoId = evento.Id }, JsonOptions);
        await _outboxStore.EnfileirarAsync(TipoEventoFila, mensagem, cancellationToken);

        return new ReceberWebhookPagamentoResult(evento.Id, JaProcessado: false);
    }
}
