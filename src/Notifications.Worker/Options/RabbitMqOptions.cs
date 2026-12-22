namespace Notifications.Worker.Options;

public sealed class RabbitMqOptions
{
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string ExchangeName { get; set; } = "assinaturas.events";
    public string QueueName { get; set; } = "notificacoes.eventos";
    public string DeadLetterExchange { get; set; } = "notificacoes.dlx";
    public string DeadLetterQueue { get; set; } = "notificacoes.eventos.dlq";
    public int MaxConsumeRetries { get; set; } = 3;

    public static readonly string[] RoutingKeys =
    [
        "auth.login_code_requested",
        "subscription.created",
        "subscription.canceled",
        "payment.succeeded",
        "payment.failed",
        "payment.refunded"
    ];
}
