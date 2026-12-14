using Assinaturas.Domain.Entities;

namespace Assinaturas.UnitTests;

public class AssinaturaTests
{
    [Fact]
    public void Deve_criar_assinatura_ativa_quando_dados_forem_validos()
    {
        var assinatura = new Assinatura(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow);

        Assert.Equal(StatusAssinatura.Ativa, assinatura.Status);
        Assert.Null(assinatura.DataCancelamentoUtc);
    }

    [Fact]
    public void Nao_deve_permitir_cancelar_assinatura_ja_cancelada()
    {
        var assinatura = new Assinatura(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow);

        assinatura.Cancelar(DateTime.UtcNow);

        Assert.Throws<InvalidOperationException>(() =>
            assinatura.Cancelar(DateTime.UtcNow));
    }
}