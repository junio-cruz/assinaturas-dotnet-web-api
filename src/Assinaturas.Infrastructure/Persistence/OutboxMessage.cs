namespace Assinaturas.Infrastructure.Persistence;

public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string TipoEvento { get; set; } = string.Empty;
    public string ConteudoJson { get; set; } = string.Empty;
    public string? TraceId { get; set; }
    public DateTime CriadoEmUtc { get; set; }
    public DateTime? PublicadoEmUtc { get; set; }
    public int Tentativas { get; set; }
    public DateTime? ProximaTentativaEmUtc { get; set; }
}
