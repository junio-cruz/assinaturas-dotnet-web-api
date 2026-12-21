using Assinaturas.Application;
using Assinaturas.Api.Endpoints;
using Assinaturas.Api.Middlewares;
using Assinaturas.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

await app.Services.ApplyMigrationsAsync();

app.UseExceptionHandler();

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "assinaturas-api"
}));

app.MapAssinaturasEndpoints();
app.MapClientesEndpoints();
app.MapPlanosEndpoints();
app.MapCobrancasEndpoints();
app.MapWebhooksEndpoints();
app.MapAuthEndpoints();

app.Run();

public partial class Program { }