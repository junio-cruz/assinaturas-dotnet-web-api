using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Notifications.Worker.Messaging;
using Notifications.Worker.Notifications;
using Notifications.Worker.Options;
using Notifications.Worker.Persistence;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Notifications.Worker.Consumer;

public sealed class NotificationConsumerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConnectionFactory _connectionFactory;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<NotificationConsumerService> _logger;

    public NotificationConsumerService(
        IServiceScopeFactory scopeFactory,
        RabbitMqConnectionFactory connectionFactory,
        IOptions<RabbitMqOptions> options,
        ILogger<NotificationConsumerService> logger)
    {
        _scopeFactory = scopeFactory;
        _connectionFactory = connectionFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Consumidor de notificações iniciado. Fila: {Queue}", _options.QueueName);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunConsumerAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Consumidor RabbitMQ de notificações caiu; reconectando em 5s.");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        _logger.LogInformation("Consumidor de notificações encerrado.");
    }

    private async Task RunConsumerAsync(CancellationToken stoppingToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var channel = connection.CreateModel();

        RabbitMqConnectionFactory.EnsureTopology(channel, _options);
        channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

        var consumer = new NotificationConsumer(
            channel,
            _scopeFactory,
            _logger,
            _options.MaxConsumeRetries);

        var consumerShutdown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.ConnectionShutdown += (_, e) =>
        {
            _logger.LogWarning("Conexão RabbitMQ do consumidor de notificações encerrada: {Reason}", e.ReplyText);
            consumerShutdown.TrySetResult();
        };

        channel.BasicConsume(
            queue: _options.QueueName,
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation("Consumindo fila '{Queue}' de notificações.", _options.QueueName);

        await consumerShutdown.Task.WaitAsync(stoppingToken);
    }

    private sealed class NotificationConsumer : AsyncEventingBasicConsumer
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger _logger;
        private readonly int _maxRetries;

        public NotificationConsumer(
            IModel model,
            IServiceScopeFactory scopeFactory,
            ILogger logger,
            int maxRetries)
            : base(model)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _maxRetries = maxRetries;
        }

        public override async Task HandleBasicDeliver(
            string consumerTag,
            ulong deliveryTag,
            bool redelivered,
            string exchange,
            string routingKey,
            IBasicProperties properties,
            ReadOnlyMemory<byte> body)
        {
            var model = Model;
            var traceId = ExtrairTraceId(properties);

            NotificacaoRecebida? notificacao;
            try
            {
                notificacao = NotificacaoRecebida.Parse(body, routingKey, traceId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Mensagem de notificação inválida; enviando para DLQ (deliveryTag {DeliveryTag}, trace_id {TraceId}).", deliveryTag, traceId);
                model.BasicNack(deliveryTag, multiple: false, requeue: false);
                return;
            }

            var processado = await TentarProcessarAsync(notificacao, CancellationToken.None);

            if (processado)
            {
                model.BasicAck(deliveryTag, multiple: false);
                return;
            }

            _logger.LogError(
                "Notificação {EventoId} ({TipoEvento}) falhou após {Max} tentativas; enviando para DLQ (trace_id {TraceId}).",
                notificacao.EventoId, notificacao.TipoEvento, _maxRetries, notificacao.TraceId);
            model.BasicNack(deliveryTag, multiple: false, requeue: false);
        }

        private async Task<bool> TentarProcessarAsync(NotificacaoRecebida notificacao, CancellationToken cancellationToken)
        {
            for (var tentativa = 1; tentativa <= _maxRetries; tentativa++)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();

                    if (await JaProcessadaAsync(scope, notificacao.EventoId, cancellationToken))
                        return true;

                    var handler = scope.ServiceProvider
                        .GetServices<INotificationHandler>()
                        .FirstOrDefault(h => h.TipoEvento == notificacao.TipoEvento)
                        ?? throw new InvalidOperationException($"Nenhum handler registrado para '{notificacao.TipoEvento}'.");

                    var email = handler.BuildEmail(notificacao.Payload);
                    if (string.IsNullOrWhiteSpace(email.Para))
                        throw new InvalidOperationException($"Evento {notificacao.EventoId} não possui destinatário de e-mail.");

                    var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
                    await sender.EnviarAsync(email, cancellationToken);

                    await MarcarComoProcessadaAsync(scope, notificacao, cancellationToken);
                    _logger.LogInformation(
                        "Notificação {EventoId} ({TipoEvento}) enviada para {Destinatario} (trace_id {TraceId}).",
                        notificacao.EventoId, notificacao.TipoEvento, email.Para, notificacao.TraceId);
                    return true;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Falha ao processar notificação {EventoId} (tentativa {Tentativa}/{Max}, trace_id {TraceId}).",
                        notificacao.EventoId, tentativa, _maxRetries, notificacao.TraceId);

                    if (tentativa < _maxRetries)
                    {
                        var delay = TimeSpan.FromMilliseconds(500 * Math.Pow(2, tentativa - 1));
                        await Task.Delay(delay, cancellationToken);
                    }
                }
            }

            return false;
        }

        private static async Task<bool> JaProcessadaAsync(
            IServiceScope scope,
            Guid eventoId,
            CancellationToken cancellationToken)
        {
            var db = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
            return await db.ProcessedNotifications
                .AnyAsync(n => n.EventId == eventoId, cancellationToken);
        }

        private static async Task MarcarComoProcessadaAsync(
            IServiceScope scope,
            NotificacaoRecebida notificacao,
            CancellationToken cancellationToken)
        {
            var db = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
            db.ProcessedNotifications.Add(new ProcessedNotification
            {
                EventId = notificacao.EventoId,
                TipoEvento = notificacao.TipoEvento,
                ProcessadoEmUtc = DateTime.UtcNow
            });

            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Corrida com reentrega da mesma mensagem: a outra já marcou como processada.
            }
        }
    }

    private sealed record NotificacaoRecebida(Guid EventoId, string TipoEvento, JsonElement Payload, string? TraceId)
    {
        public static NotificacaoRecebida Parse(ReadOnlyMemory<byte> body, string routingKey, string? traceId = null)
        {
            using var documento = JsonDocument.Parse(Encoding.UTF8.GetString(body.Span));
            var root = documento.RootElement.Clone();

            var eventoId = root.TryGetProperty("eventoId", out var el) && el.ValueKind == JsonValueKind.String &&
                           Guid.TryParse(el.GetString(), out var id)
                ? id
                : throw new JsonException("Campo 'eventoId' ausente ou inválido.");

            var tipoEvento = root.TryGetProperty("tipoEvento", out var tel) && tel.ValueKind == JsonValueKind.String
                ? tel.GetString()!
                : routingKey;

            return new NotificacaoRecebida(eventoId, tipoEvento, root, traceId);
        }
    }

    private static string? ExtrairTraceId(IBasicProperties properties)
    {
        if (properties.Headers is null)
            return null;

        foreach (var (key, value) in properties.Headers)
        {
            if (key.Equals("trace_id", StringComparison.OrdinalIgnoreCase) &&
                value is string s && !string.IsNullOrWhiteSpace(s))
                return s;
        }

        return null;
    }
}
