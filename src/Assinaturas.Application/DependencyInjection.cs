using Assinaturas.Application.UseCases.CancelarAssinatura;
using Assinaturas.Application.UseCases.CriarAssinatura;
using Assinaturas.Application.UseCases.CriarCliente;
using Assinaturas.Application.UseCases.CriarPlano;
using Assinaturas.Application.UseCases.EstornarCobranca;
using Assinaturas.Application.UseCases.GerarCobranca;
using Assinaturas.Application.UseCases.ListarAssinaturas;
using Assinaturas.Application.UseCases.ListarClientes;
using Assinaturas.Application.UseCases.ListarCobrancas;
using Assinaturas.Application.UseCases.ListarPlanos;
using Assinaturas.Application.UseCases.ObterAssinatura;
using Assinaturas.Application.UseCases.Logout;
using Assinaturas.Application.UseCases.ProcessarEventoPagamento;
using Assinaturas.Application.UseCases.ReceberWebhookPagamento;
using Assinaturas.Application.UseCases.ObterAssinatura;
using Assinaturas.Application.UseCases.ObterAssinaturaDoCliente;
using Assinaturas.Application.UseCases.PagarCobranca;
using Assinaturas.Application.UseCases.RegistrarUsuario;
using Assinaturas.Application.UseCases.RequestLoginCode;
using Assinaturas.Application.UseCases.VerifyLoginCode;
using Microsoft.Extensions.DependencyInjection;

namespace Assinaturas.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CriarAssinaturaUseCase>();
        services.AddScoped<CancelarAssinaturaUseCase>();
        services.AddScoped<ListarAssinaturasUseCase>();
        services.AddScoped<ObterAssinaturaUseCase>();
        services.AddScoped<CriarClienteUseCase>();
        services.AddScoped<ListarClientesUseCase>();
        services.AddScoped<ListarPlanosUseCase>();
        services.AddScoped<CriarPlanoUseCase>();
        services.AddScoped<GerarCobrancaUseCase>();
        services.AddScoped<ListarCobrancasUseCase>();
        services.AddScoped<EstornarCobrancaUseCase>();
        services.AddScoped<ReceberWebhookPagamentoUseCase>();
        services.AddScoped<ProcessarEventoPagamentoUseCase>();
        services.AddScoped<RequestLoginCodeUseCase>();
        services.AddScoped<VerifyLoginCodeUseCase>();
        services.AddScoped<LogoutUseCase>();
        services.AddScoped<RegistrarUsuarioUseCase>();
        services.AddScoped<ObterAssinaturaDoClienteUseCase>();
        services.AddScoped<PagarCobrancaUseCase>();

        return services;
    }
}
