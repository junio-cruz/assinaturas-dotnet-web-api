namespace Assinaturas.Application.Common.Messaging;

public interface IEventPublisher
{
    Task PublicarAsync(
        string tipoEvento,
        string conteudoJson,
        CancellationToken cancellationToken = default);

    Task PublicarNaDlqAsync(
        string tipoEvento,
        string conteudoJson,
        CancellationToken cancellationToken = default);
}
