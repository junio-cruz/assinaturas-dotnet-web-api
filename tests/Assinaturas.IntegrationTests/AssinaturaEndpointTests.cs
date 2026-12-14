using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Assinaturas.IntegrationTests;

public sealed class AssinaturasEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AssinaturasEndpointTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Post_Assinatura_Valida_Deve_Retornar_Created()
    {
        var payload = new
        {
            ClienteId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            PlanoId = Guid.Parse("11111111-1111-1111-1111-111111111111")
        };

        var response = await _client.PostAsJsonAsync("/assinaturas", payload);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}