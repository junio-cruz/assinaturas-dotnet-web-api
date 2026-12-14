using Assinaturas.Domain.Entities;

namespace Assinaturas.UnitTests;

public class PlanoTests
{
    [Fact]
    public void Deve_criar_plano_valido_quando_dados_estiverem_corretos()
    {
        var id = Guid.NewGuid();

        var plano = new Plano(id, "Pro Mensal", 199.90m);

        Assert.Equal(id, plano.Id);
        Assert.Equal("Pro Mensal", plano.Nome);
        Assert.Equal(199.90m, plano.PrecoMensal);
        Assert.True(plano.Ativo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public void Deve_lancar_excecao_quando_preco_for_menor_ou_igual_a_zero(decimal precoInvalido)
    {
        Assert.Throws<ArgumentException>(() =>
            new Plano(Guid.NewGuid(), "Básico", precoInvalido));
    }
}