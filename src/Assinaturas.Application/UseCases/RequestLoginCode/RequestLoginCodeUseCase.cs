using System.Security.Cryptography;
using System.Text.Json;
using Assinaturas.Application.Common.Auth;
using Assinaturas.Application.Common.Messaging;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.RequestLoginCode;

public sealed record RequestLoginCodeCommand(string Email);

public sealed record RequestLoginCodeResult(Guid EventoId, DateTime ExpiraEmUtc);

public sealed class RequestLoginCodeUseCase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan ValidadeCodigo = TimeSpan.FromMinutes(10);

    private readonly IDesafioLoginRepository _desafioRepository;
    private readonly IOutboxStore _outboxStore;

    public RequestLoginCodeUseCase(
        IDesafioLoginRepository desafioRepository,
        IOutboxStore outboxStore)
    {
        _desafioRepository = desafioRepository;
        _outboxStore = outboxStore;
    }

    public async Task<RequestLoginCodeResult> ExecutarAsync(
        RequestLoginCodeCommand command,
        CancellationToken cancellationToken = default)
    {
        var email = command.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new ArgumentException("E-mail inválido.");

        var agora = DateTime.UtcNow;
        var expiraEmUtc = agora.Add(ValidadeCodigo);
        var codigo = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        // Invalida desafios anteriores do mesmo e-mail antes de emitir o novo.
        await _desafioRepository.RevogarAtivosDoEmailAsync(email, agora, cancellationToken);

        var desafio = new DesafioLogin(
            Guid.NewGuid(),
            email,
            CodigoLoginHasher.Hash(email, codigo),
            agora,
            expiraEmUtc);

        // AdicionarAsync apenas registra a entidade; o SaveChanges acontece
        // dentro de EnfileirarAsync, persistindo desafio + outbox na mesma transação.
        await _desafioRepository.AdicionarAsync(desafio, cancellationToken);

        var eventoId = Guid.NewGuid();
        var mensagem = JsonSerializer.Serialize(new
        {
            eventoId,
            tipoEvento = EventosDominio.AuthLoginCodeRequested,
            email,
            codigo,
            expiraEmUtc
        }, JsonOptions);

        await _outboxStore.EnfileirarAsync(EventosDominio.AuthLoginCodeRequested, mensagem, cancellationToken);

        return new RequestLoginCodeResult(eventoId, expiraEmUtc);
    }
}
