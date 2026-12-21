namespace Assinaturas.Application.Common.Messaging;

public interface IOutboxStore
{
    Task EnfileirarAsync(
        string tipoEvento,
        string conteudoJson,
        CancellationToken cancellationToken = default);
}
