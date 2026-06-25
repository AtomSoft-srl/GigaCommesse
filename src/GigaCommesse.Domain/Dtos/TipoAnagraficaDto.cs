namespace GigaCommesse.Domain.Dtos;

public sealed class TipoAnagraficaDto
{
    public byte   TipoAnagId  { get; set; }
    public string Codice      { get; set; } = "";
    public string Descrizione { get; set; } = "";
}
