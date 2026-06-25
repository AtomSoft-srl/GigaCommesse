namespace GigaCommesse.Domain.Dtos;

public sealed class StorageEsito
{
    public bool    Ok               { get; init; }
    public string  Messaggio        { get; init; } = "";
    public int?    DocumentoId      { get; init; }
    public string? Url              { get; init; }
    public string? PercorsoRelativo { get; init; }

    public static StorageEsito Fallimento(string msg) =>
        new() { Ok = false, Messaggio = msg };
}
