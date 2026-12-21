namespace Assinaturas.Domain.Entities;

public enum TipoEventoPagamento
{
    Aprovado = 1,
    Recusado = 2,
    Estornado = 3
}

public enum StatusProcessamentoEvento
{
    Recebido = 1,
    Processado = 2,
    Falhou = 3
}

public class PagamentoEvento
{
    public Guid Id { get; private set; }
    public string IdempotencyKey { get; private set; }
    public TipoEventoPagamento TipoEvento { get; private set; }
    public Guid CobrancaId { get; private set; }
    public string PayloadJson { get; private set; }
    public StatusProcessamentoEvento StatusProcessamento { get; private set; }
    public DateTime RecebidoEmUtc { get; private set; }
    public DateTime? ProcessadoEmUtc { get; private set; }
    public int Tentativas { get; private set; }

    public PagamentoEvento(
        Guid id,
        string idempotencyKey,
        TipoEventoPagamento tipoEvento,
        Guid cobrancaId,
        string payloadJson,
        DateTime recebidoEmUtc)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("O ID do evento não pode ser vazio.", nameof(id));

        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new ArgumentException("A chave de idempotência é obrigatória.", nameof(idempotencyKey));

        if (cobrancaId == Guid.Empty)
            throw new ArgumentException("O ID da cobrança não pode ser vazio.", nameof(cobrancaId));

        Id = id;
        IdempotencyKey = idempotencyKey.Trim();
        TipoEvento = tipoEvento;
        CobrancaId = cobrancaId;
        PayloadJson = payloadJson;
        StatusProcessamento = StatusProcessamentoEvento.Recebido;
        RecebidoEmUtc = recebidoEmUtc;
        Tentativas = 0;
    }

    public void MarcarComoProcessado()
    {
        StatusProcessamento = StatusProcessamentoEvento.Processado;
        ProcessadoEmUtc = DateTime.UtcNow;
    }

    public void RegistrarFalha()
    {
        StatusProcessamento = StatusProcessamentoEvento.Falhou;
        Tentativas++;
    }
}
