using System.Text;
using Assinaturas.Application.Common.Messaging;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace Assinaturas.Infrastructure.Messaging;

public sealed class RabbitMqEventPublisher : IEventPublisher, IDisposable
{
    private readonly RabbitMqConnectionFactory _connectionFactory;
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private readonly SemaphoreSlim _channelLock = new(1, 1);
    private IModel? _channel;

    public RabbitMqEventPublisher(
        RabbitMqConnectionFactory connectionFactory,
        ILogger<RabbitMqEventPublisher> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task PublicarAsync(
        string tipoEvento,
        string conteudoJson,
        CancellationToken cancellationToken = default)
    {
        var channel = await GetChannelAsync(cancellationToken);
        Publish(channel, _connectionFactory.Options.ExchangeName, tipoEvento, conteudoJson);
    }

    public async Task PublicarNaDlqAsync(
        string tipoEvento,
        string conteudoJson,
        CancellationToken cancellationToken = default)
    {
        var channel = await GetChannelAsync(cancellationToken);
        Publish(channel, _connectionFactory.Options.DeadLetterExchange, tipoEvento, conteudoJson);
    }

    private void Publish(IModel channel, string exchange, string tipoEvento, string conteudoJson)
    {
        var body = Encoding.UTF8.GetBytes(conteudoJson);
        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        properties.ContentType = "application/json";
        properties.MessageId = Guid.NewGuid().ToString();
        properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

        channel.BasicPublish(
            exchange: exchange,
            routingKey: tipoEvento,
            mandatory: false,
            basicProperties: properties,
            body: body);
    }

    private async Task<IModel> GetChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
            return _channel;

        await _channelLock.WaitAsync(cancellationToken);
        try
        {
            if (_channel is { IsOpen: true })
                return _channel;

            var connection = await _connectionFactory.GetSharedConnectionAsync(cancellationToken);
            _channel?.Dispose();
            _channel = connection.CreateModel();
            RabbitMqConnectionFactory.EnsureTopology(_channel, _connectionFactory.Options);
            return _channel;
        }
        finally
        {
            _channelLock.Release();
        }
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _channelLock.Dispose();
    }
}
