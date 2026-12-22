using Assinaturas.Application.Common.Auth;
using Assinaturas.Application.Common.Messaging;
using Assinaturas.Domain.Repositories;
using Assinaturas.Infrastructure.Auth;
using Assinaturas.Infrastructure.Messaging;
using Assinaturas.Infrastructure.Persistence;
using Assinaturas.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Assinaturas.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Data Source=assinaturas.db";

        services.AddDbContext<AssinaturasDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddScoped<IPlanoRepository, EfPlanoRepository>();
        services.AddScoped<IAssinaturaRepository, EfAssinaturaRepository>();
        services.AddScoped<IClienteRepository, EfClienteRepository>();
        services.AddScoped<ICobrancaRepository, EfCobrancaRepository>();
        services.AddScoped<IPagamentoEventoRepository, EfPagamentoEventoRepository>();
        services.AddScoped<IDesafioLoginRepository, EfDesafioLoginRepository>();
        services.AddScoped<ISessaoAuthRepository, EfSessaoAuthRepository>();
        services.AddScoped<IUsuarioRepository, EfUsuarioRepository>();

        services.AddSingleton<ISessaoTokenService, JwtSessionTokenService>();

        services.AddSingleton<RabbitMqConnectionFactory>();
        services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
        services.AddScoped<IOutboxStore, EfOutboxStore>();

        var messagingEnabled = !string.Equals(
            configuration["Messaging:Enabled"],
            "false",
            StringComparison.OrdinalIgnoreCase);

        if (messagingEnabled)
        {
            services.AddHostedService<OutboxRelayService>();
            services.AddHostedService<PagamentoEventConsumerService>();
        }

        return services;
    }
}
