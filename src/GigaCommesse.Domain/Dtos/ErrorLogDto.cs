namespace GigaCommesse.Domain.Dtos;

public sealed class ErrorLogDto
{
    public long      Id         { get; init; }
    public string    Livello    { get; init; } = "";
    public string?   Sorgente   { get; init; }
    public string    Messaggio  { get; init; } = "";
    public string?   Eccezione  { get; init; }
    public string?   StackTrace { get; init; }
    public int?      UtenteId   { get; init; }
    public string?   IP         { get; init; }
    public DateTime  CreatedAt  { get; init; }
}
