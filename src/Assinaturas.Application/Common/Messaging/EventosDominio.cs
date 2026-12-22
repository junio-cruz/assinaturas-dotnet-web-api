namespace Assinaturas.Application.Common.Messaging;

public static class EventosDominio
{
    public const string AuthLoginCodeRequested = "auth.login_code_requested";
    public const string SubscriptionCreated = "subscription.created";
    public const string SubscriptionCanceled = "subscription.canceled";
    public const string PaymentSucceeded = "payment.succeeded";
    public const string PaymentFailed = "payment.failed";
    public const string PaymentRefunded = "payment.refunded";
}
