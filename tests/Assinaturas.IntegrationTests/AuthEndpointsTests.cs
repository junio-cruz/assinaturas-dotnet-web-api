using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Assinaturas.IntegrationTests;

public sealed class AuthEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Request_Code_Deve_Retornar_Accepted()
    {
        var response = await _client.PostAsJsonAsync("/auth/request-code", new
        {
            email = "usuario@exemplo.com"
        });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
    }

    [Fact]
    public async Task Request_Code_Com_Email_Invalido_Deve_Retornar_BadRequest()
    {
        var response = await _client.PostAsJsonAsync("/auth/request-code", new
        {
            email = "nao-e-email"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Verify_Code_Invalido_Deve_Retornar_Unauthorized()
    {
        await _client.PostAsJsonAsync("/auth/request-code", new { email = "verify@exemplo.com" });

        var response = await _client.PostAsJsonAsync("/auth/verify-code", new
        {
            email = "verify@exemplo.com",
            codigo = "000000"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_Sem_Token_Deve_Retornar_Unauthorized()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/auth/logout");
        request.Headers.Add("X-Test-No-Auth", "true");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
