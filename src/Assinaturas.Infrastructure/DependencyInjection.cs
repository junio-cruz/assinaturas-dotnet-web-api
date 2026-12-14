using Assinaturas.Domain.Repositories;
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

        return services;
    }
}