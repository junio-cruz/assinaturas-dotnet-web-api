namespace Assinaturas.Domain.Entities;

public class SessaoAuth
{
    public Guid Id { get; private set; }
    public string Email { get; private set; }
    public DateTime CriadoEmUtc { get; private set; }
    public DateTime ExpiraEmUtc { get; private set; }
    public DateTime? RevogadaEmUtc { get; private set; }

    public SessaoAuth(Guid id, string email, DateTime criadoEmUtc, DateTime expiraEmUtc)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("O ID da sessão não pode ser vazio.", nameof(id));

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("O e-mail é obrigatório.", nameof(email));

        Id = id;
        Email = email.Trim().ToLowerInvariant();
        CriadoEmUtc = criadoEmUtc;
        ExpiraEmUtc = expiraEmUtc;
    }

    public bool Ativa(DateTime agoraUtc) =>
        RevogadaEmUtc is null && ExpiraEmUtc > agoraUtc;

    public void Revogar(DateTime revogadaEmUtc) => RevogadaEmUtc = revogadaEmUtc;
}
