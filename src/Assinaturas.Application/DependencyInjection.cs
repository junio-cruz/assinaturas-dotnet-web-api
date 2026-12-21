using Assinaturas.Application.UseCases.CancelarAssinatura;
using Assinaturas.Application.UseCases.CriarAssinatura;
using Assinaturas.Application.UseCases.CriarCliente;
using Assinaturas.Application.UseCases.EmitirCodigoLogin;
using Assinaturas.Application.UseCases.GerarCobranca;
using Assinaturas.Application.UseCases.ListarAssinaturas;
using Assinaturas.Application.UseCases.ListarClientes;
using Assinaturas.Application.UseCases.ListarCobrancas;
using Assinaturas.Application.UseCases.ListarPlanos;
using Assinaturas.Application.UseCases.ProcessarEventoPagamento;
using Assinaturas.Application.UseCases.ReceberWebhookPagamento;
using Microsoft.Extensions.DependencyInjection;

namespace Assinaturas.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CriarAssinaturaUseCase>();
        services.AddScoped<CancelarAssinaturaUseCase>();
        services.AddScoped<ListarAssinaturasUseCase>();
        services.AddScoped<CriarClienteUseCase>();
        services.AddScoped<ListarClientesUseCase>();
        services.AddScoped<ListarPlanosUseCase>();
        services.AddScoped<GerarCobrancaUseCase>();
        services.AddScoped<ListarCobrancasUseCase>();
        services.AddScoped<ReceberWebhookPagamentoUseCase>();
        services.AddScoped<ProcessarEventoPagamentoUseCase>();
        services.AddScoped<EmitirCodigoLoginUseCase>();

        return services;
    }
}
