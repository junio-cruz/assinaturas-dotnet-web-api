namespace Assinaturas.Infrastructure.Messaging;

public sealed class RabbitMqOptions
{
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string ExchangeName { get; set; } = "assinaturas.events";
    public string DeadLetterExchange { get; set; } = "assinaturas.dlx";
    public string QueueName { get; set; } = "pagamentos.eventos";
    public string DeadLetterQueue { get; set; } = "pagamentos.eventos.dlq";
    public int MaxPublishRetries { get; set; } = 8;
    public int MaxConsumeRetries { get; set; } = 3;
}
