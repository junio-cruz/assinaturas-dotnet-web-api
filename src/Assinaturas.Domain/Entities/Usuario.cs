namespace Assinaturas.Domain.Entities;

public enum RoleUsuario
{
    Admin = 1,
    Customer = 2
}

/// <summary>
/// Usuário autenticável do sistema. Customers são vinculados a um Cliente
/// (ownership: o customerId do JWT deriva de Usuario.ClienteId, nunca do request).
/// </summary>
public class Usuario
{
    public Guid Id { get; private set; }
    public string Email { get; private set; }
    public string Nome { get; private set; }
    public RoleUsuario Role { get; private set; }
    public Guid? ClienteId { get; private set; }
    public DateTime DataCadastroUtc { get; private set; }

    public Usuario(
        Guid id,
        string email,
        string nome,
        RoleUsuario role,
        Guid? clienteId,
        DateTime dataCadastroUtc)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("O ID do usuário não pode ser vazio.", nameof(id));

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("O e-mail do usuário é obrigatório.", nameof(email));

        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("O nome do usuário é obrigatório.", nameof(nome));

        if (role == RoleUsuario.Customer && clienteId is null)
            throw new ArgumentException("Usuário Customer precisa estar vinculado a um cliente.", nameof(clienteId));

        Id = id;
        Email = email.Trim().ToLowerInvariant();
        Nome = nome.Trim();
        Role = role;
        ClienteId = clienteId;
        DataCadastroUtc = dataCadastroUtc;
    }
}
