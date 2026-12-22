using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Notifications.Worker.Consumer;
using Notifications.Worker.Messaging;
using Notifications.Worker.Notifications;
using Notifications.Worker.Notifications.Handlers;
using Notifications.Worker.Options;
using Notifications.Worker.Persistence;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));

var connectionString = builder.Configuration.GetConnectionString("NotificationsDb")
    ?? "Data Source=notificacoes.db";

builder.Services.AddDbContext<NotificationsDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddSingleton<RabbitMqConnectionFactory>(sp =>
    new RabbitMqConnectionFactory(sp.GetRequiredService<IOptions<RabbitMqOptions>>().Value));

builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();

builder.Services.AddSingleton<INotificationHandler, AuthLoginCodeHandler>();
builder.Services.AddSingleton<INotificationHandler, SubscriptionCreatedHandler>();
builder.Services.AddSingleton<INotificationHandler, SubscriptionCanceledHandler>();
builder.Services.AddSingleton<INotificationHandler, PaymentSucceededHandler>();
builder.Services.AddSingleton<INotificationHandler, PaymentFailedHandler>();
builder.Services.AddSingleton<INotificationHandler, PaymentRefundedHandler>();

builder.Services.AddHostedService<NotificationConsumerService>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
    await db.Database.EnsureCreatedAsync();
}

await host.RunAsync();
