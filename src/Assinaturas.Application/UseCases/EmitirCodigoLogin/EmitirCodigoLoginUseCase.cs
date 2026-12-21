using System.Security.Cryptography;
using System.Text.Json;
using Assinaturas.Application.Common.Messaging;

namespace Assinaturas.Application.UseCases.EmitirCodigoLogin;

public sealed record EmitirCodigoLoginCommand(string Email);

public sealed record EmitirCodigoLoginResult(Guid EventoId, DateTime ExpiraEmUtc);

public sealed class EmitirCodigoLoginUseCase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan ValidadeCodigo = TimeSpan.FromMinutes(10);

    private readonly IOutboxStore _outboxStore;

    public EmitirCodigoLoginUseCase(IOutboxStore outboxStore)
    {
        _outboxStore = outboxStore;
    }

    public async Task<EmitirCodigoLoginResult> ExecutarAsync(
        EmitirCodigoLoginCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Email) || !command.Email.Contains('@'))
            throw new ArgumentException("E-mail inválido.");

        var eventoId = Guid.NewGuid();
        var expiraEmUtc = DateTime.UtcNow.Add(ValidadeCodigo);
        var codigo = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        var mensagem = JsonSerializer.Serialize(new
        {
            eventoId,
            tipoEvento = EventosDominio.AuthLoginCodeRequested,
            email = command.Email.Trim().ToLowerInvariant(),
            codigo,
            expiraEmUtc
        }, JsonOptions);

        await _outboxStore.EnfileirarAsync(EventosDominio.AuthLoginCodeRequested, mensagem, cancellationToken);

        return new EmitirCodigoLoginResult(eventoId, expiraEmUtc);
    }
}
