using Assinaturas.Application.UseCases.CriarAssinatura;
using Assinaturas.Application.UseCases.CancelarAssinatura;
using Assinaturas.Application.UseCases.ListarAssinaturas;
using Microsoft.Extensions.DependencyInjection;

namespace Assinaturas.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CriarAssinaturaUseCase>();
        services.AddScoped<CancelarAssinaturaUseCase>();
        services.AddScoped<ListarAssinaturasUseCase>();

        return services;
    }
}