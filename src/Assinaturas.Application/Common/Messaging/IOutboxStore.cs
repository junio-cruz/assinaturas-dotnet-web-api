namespace Assinaturas.Application.Common.Messaging;

public interface IOutboxStore
{
    Task EnfileirarAsync(
        string tipoEvento,
        string conteudoJson,
        CancellationToken cancellationToken = default);

    /// <summary>Persiste alterações pendentes sem enfileirar evento (use cases sem outbox).</summary>
    Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default);
}
