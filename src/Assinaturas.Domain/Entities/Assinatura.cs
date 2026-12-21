namespace Assinaturas.Domain.Entities;

public enum StatusAssinatura
{
    Ativa = 1,
    Cancelada = 2
}

public class Assinatura
{
    public Guid Id { get; private set; }
    public Guid ClienteId { get; private set; }
    public Guid PlanoId { get; private set; }
    public StatusAssinatura Status { get; private set; }
    public DateTime DataInicioUtc { get; private set; }
    public DateTime? DataCancelamentoUtc { get; private set; }
    public string? IdempotencyKey { get; private set; }
    public int Versao { get; private set; }

    public Assinatura(Guid id, Guid clienteId, Guid planoId, DateTime dataInicioUtc, string? idempotencyKey = null)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("O ID da assinatura não pode ser vazio.", nameof(id));

        if (clienteId == Guid.Empty)
            throw new ArgumentException("O ID do cliente não pode ser vazio.", nameof(clienteId));

        if (planoId == Guid.Empty)
            throw new ArgumentException("O ID do plano não pode ser vazio.", nameof(planoId));

        Id = id;
        ClienteId = clienteId;
        PlanoId = planoId;
        Status = StatusAssinatura.Ativa;
        DataInicioUtc = dataInicioUtc;
        IdempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
        Versao = 1;
    }

    public void Cancelar(DateTime dataCancelamentoUtc)
    {
        if (Status == StatusAssinatura.Cancelada)
            throw new InvalidOperationException("A assinatura já está cancelada.");

        Status = StatusAssinatura.Cancelada;
        DataCancelamentoUtc = dataCancelamentoUtc;
        Versao++;
    }

    public void TrocarPlano(Guid novoPlanoId)
    {
        if (Status == StatusAssinatura.Cancelada)
            throw new InvalidOperationException("Não é possível trocar o plano de uma assinatura cancelada.");

        if (novoPlanoId == Guid.Empty)
            throw new ArgumentException("O novo ID do plano não pode ser vazio.", nameof(novoPlanoId));

        PlanoId = novoPlanoId;
        Versao++;
    }
}