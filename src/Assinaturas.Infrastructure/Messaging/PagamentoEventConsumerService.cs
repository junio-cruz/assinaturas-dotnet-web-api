using System.Text.Json;
using Assinaturas.Application.UseCases.ProcessarEventoPagamento;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Assinaturas.Infrastructure.Messaging;

public sealed class PagamentoEventConsumerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConnectionFactory _connectionFactory;
    private readonly ILogger<PagamentoEventConsumerService> _logger;

    public PagamentoEventConsumerService(
        IServiceScopeFactory scopeFactory,
        RabbitMqConnectionFactory connectionFactory,
        ILogger<PagamentoEventConsumerService> logger)
    {
        _scopeFactory = scopeFactory;
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Consumidor de eventos de pagamento iniciado.");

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
                _logger.LogError(ex, "Consumidor RabbitMQ caiu; reconectando em 5s.");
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

        _logger.LogInformation("Consumidor de eventos de pagamento encerrado.");
    }

    private async Task RunConsumerAsync(CancellationToken stoppingToken)
    {
        var options = _connectionFactory.Options;
        using var connection = _connectionFactory.CreateConnection();
        using var channel = connection.CreateModel();

        RabbitMqConnectionFactory.EnsureTopology(channel, options);
        channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

        var consumer = new PagamentoEventConsumer(
            channel,
            _scopeFactory,
            _logger,
            options.MaxConsumeRetries);

        var consumerShutdown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.ConnectionShutdown += (_, e) =>
        {
            _logger.LogWarning("Conexão RabbitMQ do consumidor encerrada: {Reason}", e.ReplyText);
            consumerShutdown.TrySetResult();
        };

        channel.BasicConsume(
            queue: options.QueueName,
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation("Consumindo fila '{Queue}'.", options.QueueName);

        await consumerShutdown.Task.WaitAsync(stoppingToken);
    }

    private sealed class PagamentoEventConsumer : AsyncEventingBasicConsumer
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger _logger;
        private readonly int _maxRetries;

        public PagamentoEventConsumer(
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
            Guid eventoId;

            try
            {
                using var documento = JsonDocument.Parse(body);
                eventoId = documento.RootElement.GetProperty("eventoId").GetGuid();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Mensagem inválida recebida; descartando (deliveryTag {DeliveryTag}, trace_id {TraceId}).", deliveryTag, traceId);
                model.BasicNack(deliveryTag, multiple: false, requeue: false);
                return;
            }

            var processado = await TentarProcessarAsync(eventoId, traceId, CancellationToken.None);

            if (processado)
            {
                model.BasicAck(deliveryTag, multiple: false);
                return;
            }

            _logger.LogError("Evento {EventoId} falhou após retries; enviando para DLQ (deliveryTag {DeliveryTag}, trace_id {TraceId}).", eventoId, deliveryTag, traceId);
            await MarcarEventoComoFalhoAsync(eventoId, CancellationToken.None);
            model.BasicNack(deliveryTag, multiple: false, requeue: false);
        }

        private async Task<bool> TentarProcessarAsync(Guid eventoId, string? traceId, CancellationToken cancellationToken)
        {
            for (var tentativa = 1; tentativa <= _maxRetries; tentativa++)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var useCase = scope.ServiceProvider.GetRequiredService<ProcessarEventoPagamentoUseCase>();
                    await useCase.ExecutarAsync(
                        new ProcessarEventoPagamentoCommand(eventoId),
                        cancellationToken);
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
                        "Falha ao processar evento {EventoId} (tentativa {Tentativa}/{Max}, trace_id {TraceId}).",
                        eventoId, tentativa, _maxRetries, traceId);

                    if (tentativa < _maxRetries)
                    {
                        var delay = TimeSpan.FromMilliseconds(500 * Math.Pow(2, tentativa - 1));
                        await Task.Delay(delay, cancellationToken);
                    }
                }
            }

            return false;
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

        private async Task MarcarEventoComoFalhoAsync(Guid eventoId, CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var eventos = scope.ServiceProvider.GetRequiredService<IPagamentoEventoRepository>();
                var evento = await eventos.ObterPorIdAsync(eventoId, cancellationToken);
                if (evento is null || evento.StatusProcessamento == StatusProcessamentoEvento.Processado)
                    return;

                evento.RegistrarFalha();
                await eventos.AtualizarAsync(evento, cancellationToken);

                var dbContext = scope.ServiceProvider
                    .GetRequiredService<Assinaturas.Infrastructure.Persistence.AssinaturasDbContext>();
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Não foi possível marcar evento {EventoId} como falho.", eventoId);
            }
        }
    }
}
