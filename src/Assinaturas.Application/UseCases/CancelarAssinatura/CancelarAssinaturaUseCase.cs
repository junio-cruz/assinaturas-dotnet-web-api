using System.Text.Json;
using Assinaturas.Application.Common.Messaging;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.CancelarAssinatura;

public sealed record CancelarAssinaturaCommand(Guid AssinaturaId, string? Motivo = null);

public sealed class CancelarAssinaturaUseCase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IAssinaturaRepository _assinaturaRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly IPlanoRepository _planoRepository;
    private readonly IOutboxStore _outboxStore;

    public CancelarAssinaturaUseCase(
        IAssinaturaRepository assinaturaRepository,
        IClienteRepository clienteRepository,
        IPlanoRepository planoRepository,
        IOutboxStore outboxStore)
    {
        _assinaturaRepository = assinaturaRepository;
        _clienteRepository = clienteRepository;
        _planoRepository = planoRepository;
        _outboxStore = outboxStore;
    }

    public async Task ExecutarAsync(
        CancelarAssinaturaCommand command,
        CancellationToken cancellationToken = default)
    {
        var assinatura = await _assinaturaRepository.ObterPorIdAsync(command.AssinaturaId, cancellationToken)
            ?? throw new KeyNotFoundException($"Assinatura '{command.AssinaturaId}' não encontrada.");

        // Idempotente: assinatura já cancelada retorna sem erro e sem novo evento.
        if (assinatura.Status == StatusAssinatura.Cancelada)
            return;

        var canceladoEmUtc = DateTime.UtcNow;
        assinatura.Cancelar(canceladoEmUtc);

        await _assinaturaRepository.AtualizarAsync(assinatura, cancellationToken);

        var cliente = await _clienteRepository.ObterPorIdAsync(assinatura.ClienteId, cancellationToken);
        var plano = await _planoRepository.ObterPorIdAsync(assinatura.PlanoId, cancellationToken);

        var eventoId = Guid.NewGuid();
        var mensagem = JsonSerializer.Serialize(new
        {
            eventoId,
            tipoEvento = EventosDominio.SubscriptionCanceled,
            assinaturaId = assinatura.Id,
            clienteId = assinatura.ClienteId,
            clienteNome = cliente?.Nome,
            clienteEmail = cliente?.Email,
            planoId = assinatura.PlanoId,
            planoNome = plano?.Nome,
            motivo = string.IsNullOrWhiteSpace(command.Motivo) ? null : command.Motivo.Trim(),
            canceladoEmUtc,
            acessoAteUtc = canceladoEmUtc
        }, JsonOptions);

        await _outboxStore.EnfileirarAsync(EventosDominio.SubscriptionCanceled, mensagem, cancellationToken);
    }
}
