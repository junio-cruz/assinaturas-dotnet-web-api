namespace Assinaturas.Domain.Entities;

public class Plano
{
    public Guid Id { get; private set; }
    public string Nome { get; private set; }
    public decimal PrecoMensal { get; private set; }
    public bool Ativo { get; private set; }

    public Plano(Guid id, string nome, decimal precoMensal, bool ativo = true)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("O ID do plano não pode ser vazio.", nameof(id));

        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("O nome do plano é obrigatório.", nameof(nome));

        if (precoMensal <= 0)
            throw new ArgumentException("O preço mensal deve ser maior que zero.", nameof(precoMensal));

        Id = id;
        Nome = nome.Trim();
        PrecoMensal = precoMensal;
        Ativo = ativo;
    }

    public void AlterarPreco(decimal novoPreco)
    {
        if (novoPreco <= 0)
            throw new ArgumentException("O preço mensal deve ser maior que zero.", nameof(novoPreco));

        PrecoMensal = novoPreco;
    }

    public void Desativar() => Ativo = false;
}
