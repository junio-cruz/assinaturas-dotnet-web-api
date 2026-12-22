using System.Text;
using Assinaturas.Application;
using Assinaturas.Api.Endpoints;
using Assinaturas.Api.Middlewares;
using Assinaturas.Domain.Repositories;
using Assinaturas.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? "dev-only-key-troque-em-producao-0123456789abcdef0123456789abcdef";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "assinaturas-api";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "assinaturas-painel";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };

        // Mantém os nomes literais das claims ("role", "customerId", "sid")
        // sem o mapeamento para ClaimTypes do JwtSecurityTokenHandler.
        options.MapInboundClaims = false;

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var sessaoId = context.Principal?.FindFirst("sid")?.Value;
                if (!Guid.TryParse(sessaoId, out var id))
                {
                    context.Fail("Token sem identificador de sessão.");
                    return;
                }

                var sessoes = context.HttpContext.RequestServices
                    .GetRequiredService<ISessaoAuthRepository>();
                var sessao = await sessoes.ObterPorIdAsync(id, context.HttpContext.RequestAborted);

                if (sessao?.Ativa(DateTime.UtcNow) != true)
                    context.Fail("Sessão revogada ou expirada.");
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireAuthenticatedUser().RequireClaim("role", "Admin"));

    options.AddPolicy("CustomerOnly", policy =>
        policy.RequireAuthenticatedUser().RequireClaim("role", "Customer"));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("painel", policy => policy
        .WithOrigins(
            "http://localhost:3000",
            "http://127.0.0.1:3000")
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

await app.Services.ApplyMigrationsAsync();

app.UseExceptionHandler();
app.UseMiddleware<TraceContextMiddleware>();
app.UseCors("painel");
app.UseAuthentication();
app.UseAuthorization();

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
app.MapMeEndpoints();

app.Run();

public partial class Program { }
