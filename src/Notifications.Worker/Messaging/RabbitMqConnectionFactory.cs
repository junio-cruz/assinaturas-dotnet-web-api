using Notifications.Worker.Options;
using RabbitMQ.Client;

namespace Notifications.Worker.Messaging;

public sealed class RabbitMqConnectionFactory
{
    private readonly RabbitMqOptions _options;

    public RabbitMqConnectionFactory(RabbitMqOptions options)
    {
        _options = options;
    }

    public RabbitMqOptions Options => _options;

    public IConnection CreateConnection()
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
            DispatchConsumersAsync = true
        };

        return factory.CreateConnection("notifications-worker");
    }

    public static void EnsureTopology(IModel channel, RabbitMqOptions options)
    {
        channel.ExchangeDeclare(options.ExchangeName, ExchangeType.Direct, durable: true, autoDelete: false);
        channel.ExchangeDeclare(options.DeadLetterExchange, ExchangeType.Direct, durable: true, autoDelete: false);

        channel.QueueDeclare(
            queue: options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object>
            {
                ["x-dead-letter-exchange"] = options.DeadLetterExchange
            });

        channel.QueueDeclare(
            queue: options.DeadLetterQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        foreach (var routingKey in RabbitMqOptions.RoutingKeys)
        {
            channel.QueueBind(options.QueueName, options.ExchangeName, routingKey);
            channel.QueueBind(options.DeadLetterQueue, options.DeadLetterExchange, routingKey);
        }
    }
}
