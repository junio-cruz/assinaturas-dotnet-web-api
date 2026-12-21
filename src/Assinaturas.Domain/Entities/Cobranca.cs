namespace Assinaturas.Domain.Entities;

public enum StatusCobranca
{
    Pendente = 1,
    Paga = 2,
    Recusada = 3,
    Estornada = 4
}

public class Cobranca
{
    public Guid Id { get; private set; }
    public Guid AssinaturaId { get; private set; }
    public decimal Valor { get; private set; }
    public StatusCobranca Status { get; private set; }
    public DateTime VencimentoUtc { get; private set; }
    public DateTime? PagoEmUtc { get; private set; }
    public string? IdempotencyKey { get; private set; }
    public int Versao { get; private set; }

    public Cobranca(
        Guid id,
        Guid assinaturaId,
        decimal valor,
        DateTime vencimentoUtc,
        string? idempotencyKey = null)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("O ID da cobrança não pode ser vazio.", nameof(id));

        if (assinaturaId == Guid.Empty)
            throw new ArgumentException("O ID da assinatura não pode ser vazio.", nameof(assinaturaId));

        if (valor <= 0)
            throw new ArgumentException("O valor da cobrança deve ser maior que zero.", nameof(valor));

        Id = id;
        AssinaturaId = assinaturaId;
        Valor = valor;
        Status = StatusCobranca.Pendente;
        VencimentoUtc = vencimentoUtc;
        IdempotencyKey = idempotencyKey;
        Versao = 1;
    }

    public void MarcarComoPaga(DateTime pagoEmUtc)
    {
        if (Status == StatusCobranca.Paga)
            return;

        if (Status != StatusCobranca.Pendente)
            throw new InvalidOperationException($"Não é possível marcar como paga uma cobrança em status '{Status}'.");

        Status = StatusCobranca.Paga;
        PagoEmUtc = pagoEmUtc;
        Versao++;
    }

    public void MarcarComoRecusada()
    {
        if (Status == StatusCobranca.Recusada)
            return;

        if (Status != StatusCobranca.Pendente)
            throw new InvalidOperationException($"Não é possível marcar como recusada uma cobrança em status '{Status}'.");

        Status = StatusCobranca.Recusada;
        Versao++;
    }

    public void Estornar()
    {
        if (Status == StatusCobranca.Estornada)
            return;

        if (Status != StatusCobranca.Paga)
            throw new InvalidOperationException($"Não é possível estornar uma cobrança em status '{Status}'.");

        Status = StatusCobranca.Estornada;
        Versao++;
    }
}
