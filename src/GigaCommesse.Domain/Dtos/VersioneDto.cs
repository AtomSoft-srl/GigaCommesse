namespace GigaCommesse.Domain.Dtos;

public sealed class VersioneDto
{
    public string    Versione          { get; init; } = "";
    public DateTime? DataPubblicazione { get; init; }
    public string?   DescrizioneMini   { get; init; }
    public string?   DescrizioneEstesa { get; init; }
}
