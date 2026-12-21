using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.ProcessarEventoPagamento;

public sealed record ProcessarEventoPagamentoCommand(Guid EventoId);

public sealed class ProcessarEventoPagamentoUseCase
{
    private readonly IPagamentoEventoRepository _eventoRepository;
    private readonly ICobrancaRepository _cobrancaRepository;

    public ProcessarEventoPagamentoUseCase(
        IPagamentoEventoRepository eventoRepository,
        ICobrancaRepository cobrancaRepository)
    {
        _eventoRepository = eventoRepository;
        _cobrancaRepository = cobrancaRepository;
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
    }
}
