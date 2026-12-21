using Assinaturas.Application.Common.Messaging;
using Assinaturas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Assinaturas.Infrastructure.Messaging;

public sealed class OutboxRelayService : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private const int BatchSize = 20;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConnectionFactory _connectionFactory;
    private readonly ILogger<OutboxRelayService> _logger;

    public OutboxRelayService(
        IServiceScopeFactory scopeFactory,
        RabbitMqConnectionFactory connectionFactory,
        ILogger<OutboxRelayService> logger)
    {
        _scopeFactory = scopeFactory;
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OutboxRelay iniciado.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingMessagesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha ao processar outbox; nova tentativa no próximo ciclo.");
            }

            try
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("OutboxRelay encerrado.");
    }

    private async Task ProcessPendingMessagesAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AssinaturasDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();

        var agora = DateTime.UtcNow;
        var pendentes = await dbContext.OutboxMessages
            .Where(m => m.PublicadoEmUtc == null &&
                        (m.ProximaTentativaEmUtc == null || m.ProximaTentativaEmUtc <= agora))
            .OrderBy(m => m.CriadoEmUtc)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        if (pendentes.Count == 0)
            return;

        foreach (var mensagem in pendentes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var maxTentativas = _connectionFactory.Options.MaxPublishRetries;

            try
            {
                if (mensagem.Tentativas >= maxTentativas)
                {
                    await publisher.PublicarNaDlqAsync(
                        mensagem.TipoEvento,
                        mensagem.ConteudoJson,
                        mensagem.TraceId,
                        cancellationToken);
                    _logger.LogWarning(
                        "Mensagem de outbox {Id} excedeu {Max} tentativas e foi enviada à DLQ.",
                        mensagem.Id, maxTentativas);
                }
                else
                {
                    await publisher.PublicarAsync(
                        mensagem.TipoEvento,
                        mensagem.ConteudoJson,
                        mensagem.TraceId,
                        cancellationToken);
                }

                mensagem.PublicadoEmUtc = DateTime.UtcNow;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                mensagem.Tentativas++;
                var backoffSegundos = Math.Min(Math.Pow(2, mensagem.Tentativas), 300);
                mensagem.ProximaTentativaEmUtc = DateTime.UtcNow.AddSeconds(backoffSegundos);
                _logger.LogWarning(
                    ex,
                    "Falha ao publicar mensagem de outbox {Id} (tentativa {Tentativa}); próxima tentativa em {Segundos}s.",
                    mensagem.Id, mensagem.Tentativas, backoffSegundos);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
