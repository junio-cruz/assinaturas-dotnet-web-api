using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace Assinaturas.Infrastructure.Messaging;

public sealed class RabbitMqConnectionFactory
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMqConnectionFactory> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _sharedConnection;

    public RabbitMqConnectionFactory(
        IConfiguration configuration,
        ILogger<RabbitMqConnectionFactory> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public RabbitMqOptions Options => new()
    {
        HostName = _configuration["RabbitMq:HostName"] ?? "localhost",
        Port = int.TryParse(_configuration["RabbitMq:Port"], out var port) ? port : 5672,
        UserName = _configuration["RabbitMq:UserName"] ?? "guest",
        Password = _configuration["RabbitMq:Password"] ?? "guest",
        VirtualHost = _configuration["RabbitMq:VirtualHost"] ?? "/",
        ExchangeName = _configuration["RabbitMq:ExchangeName"] ?? "assinaturas.events",
        DeadLetterExchange = _configuration["RabbitMq:DeadLetterExchange"] ?? "assinaturas.dlx",
        QueueName = _configuration["RabbitMq:QueueName"] ?? "pagamentos.eventos",
        DeadLetterQueue = _configuration["RabbitMq:DeadLetterQueue"] ?? "pagamentos.eventos.dlq",
        NotificationQueueName = _configuration["RabbitMq:NotificationQueueName"] ?? "notificacoes.eventos",
        NotificationDeadLetterExchange = _configuration["RabbitMq:NotificationDeadLetterExchange"] ?? "notificacoes.dlx",
        NotificationDeadLetterQueue = _configuration["RabbitMq:NotificationDeadLetterQueue"] ?? "notificacoes.eventos.dlq",
        MaxPublishRetries = int.TryParse(_configuration["RabbitMq:MaxPublishRetries"], out var mpr) ? mpr : 8,
        MaxConsumeRetries = int.TryParse(_configuration["RabbitMq:MaxConsumeRetries"], out var mcr) ? mcr : 3
    };

    public IConnection CreateConnection()
    {
        var options = Options;
        var factory = new ConnectionFactory
        {
            HostName = options.HostName,
            Port = options.Port,
            UserName = options.UserName,
            Password = options.Password,
            VirtualHost = options.VirtualHost,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
            DispatchConsumersAsync = true
        };

        return factory.CreateConnection("assinaturas-api");
    }

    public async Task<IConnection> GetSharedConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (_sharedConnection?.IsOpen == true)
            return _sharedConnection;

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_sharedConnection?.IsOpen == true)
                return _sharedConnection;

            _sharedConnection?.Dispose();
            _sharedConnection = CreateConnection();
            _logger.LogInformation("Conexão RabbitMQ estabelecida em {Host}:{Port}", Options.HostName, Options.Port);
            return _sharedConnection;
        }
        finally
        {
            _lock.Release();
        }
    }

    public static void EnsureTopology(IModel channel, RabbitMqOptions options)
    {
        channel.ExchangeDeclare(options.ExchangeName, ExchangeType.Direct, durable: true, autoDelete: false);
        channel.ExchangeDeclare(options.DeadLetterExchange, ExchangeType.Direct, durable: true, autoDelete: false);

        var queueArgs = new Dictionary<string, object>
        {
            ["x-dead-letter-exchange"] = options.DeadLetterExchange
        };

        channel.QueueDeclare(
            queue: options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: queueArgs);

        channel.QueueDeclare(
            queue: options.DeadLetterQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        channel.QueueBind(options.QueueName, options.ExchangeName, "pagamento.evento.recebido");
        channel.QueueBind(options.DeadLetterQueue, options.DeadLetterExchange, "pagamento.evento.recebido");

        // Topologia do Notifications.Worker: fila dedicada aos eventos de domínio
        // consumidos para envio de e-mail, com DLX/DLQ próprias.
        channel.ExchangeDeclare(options.NotificationDeadLetterExchange, ExchangeType.Direct, durable: true, autoDelete: false);

        var notificationQueueArgs = new Dictionary<string, object>
        {
            ["x-dead-letter-exchange"] = options.NotificationDeadLetterExchange
        };

        channel.QueueDeclare(
            queue: options.NotificationQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: notificationQueueArgs);

        channel.QueueDeclare(
            queue: options.NotificationDeadLetterQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        foreach (var routingKey in RabbitMqOptions.NotificationRoutingKeys)
        {
            channel.QueueBind(options.NotificationQueueName, options.ExchangeName, routingKey);
            channel.QueueBind(options.NotificationDeadLetterQueue, options.NotificationDeadLetterExchange, routingKey);
        }
    }
}
