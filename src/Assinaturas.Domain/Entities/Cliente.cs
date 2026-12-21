namespace Assinaturas.Domain.Entities;

public class Cliente
{
    public Guid Id { get; private set; }
    public string Nome { get; private set; }
    public string Email { get; private set; }
    public string? Documento { get; private set; }
    public DateTime DataCadastroUtc { get; private set; }

    public Cliente(Guid id, string nome, string email, string? documento, DateTime dataCadastroUtc)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("O ID do cliente não pode ser vazio.", nameof(id));

        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("O nome do cliente é obrigatório.", nameof(nome));

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("O e-mail do cliente é obrigatório.", nameof(email));

        Id = id;
        Nome = nome.Trim();
        Email = email.Trim().ToLowerInvariant();
        Documento = string.IsNullOrWhiteSpace(documento) ? null : documento.Trim();
        DataCadastroUtc = dataCadastroUtc;
    }
}
