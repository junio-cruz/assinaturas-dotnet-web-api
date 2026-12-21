using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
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
        var clienteResponse = await _client.PostAsJsonAsync("/clientes", new
        {
            nome = "Cliente Teste",
            email = "cliente.teste@exemplo.com"
        });
        Assert.Equal(HttpStatusCode.Created, clienteResponse.StatusCode);

        var cliente = await clienteResponse.Content.ReadFromJsonAsync<JsonElement>();
        var clienteId = cliente.GetProperty("id").GetGuid();

        var payload = new
        {
            clienteId,
            planoId = Guid.Parse("11111111-1111-1111-1111-111111111111")
        };

        var response = await _client.PostAsJsonAsync("/assinaturas", payload);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
