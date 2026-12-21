namespace Assinaturas.Domain.Entities;

public class DesafioLogin
{
    public const int MaximoTentativas = 5;

    public Guid Id { get; private set; }
    public string Email { get; private set; }
    public string CodigoHash { get; private set; }
    public DateTime CriadoEmUtc { get; private set; }
    public DateTime ExpiraEmUtc { get; private set; }
    public int Tentativas { get; private set; }
    public DateTime? UsadoEmUtc { get; private set; }
    public DateTime? RevogadoEmUtc { get; private set; }

    public DesafioLogin(
        Guid id,
        string email,
        string codigoHash,
        DateTime criadoEmUtc,
        DateTime expiraEmUtc)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("O ID do desafio não pode ser vazio.", nameof(id));

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("O e-mail é obrigatório.", nameof(email));

        if (string.IsNullOrWhiteSpace(codigoHash))
            throw new ArgumentException("O hash do código é obrigatório.", nameof(codigoHash));

        Id = id;
        Email = email.Trim().ToLowerInvariant();
        CodigoHash = codigoHash;
        CriadoEmUtc = criadoEmUtc;
        ExpiraEmUtc = expiraEmUtc;
        Tentativas = 0;
    }

    public bool EstaAtivo(DateTime agoraUtc) =>
        UsadoEmUtc is null && RevogadoEmUtc is null && ExpiraEmUtc > agoraUtc;

    public bool EsgotouTentativas => Tentativas >= MaximoTentativas;

    public void RegistrarTentativa() => Tentativas++;

    public void MarcarComoUsado(DateTime usadoEmUtc) => UsadoEmUtc = usadoEmUtc;

    public void Revogar(DateTime revogadoEmUtc) => RevogadoEmUtc = revogadoEmUtc;
}
