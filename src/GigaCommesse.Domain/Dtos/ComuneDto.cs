namespace GigaCommesse.Domain.Dtos;

/// <summary>Riga di GEO.sp_Comuni_Search — usata anche per l'autocomplete.</summary>
public sealed class ComuneDto
{
    public int     Id             { get; init; }
    public string  Nome           { get; init; } = "";
    public string? CAP            { get; init; }
    public string  ProvinciaSigla { get; init; } = "";
    public string  ProvinciaNome  { get; init; } = "";
    public string  NomeCompleto   { get; init; } = "";  // "Nome (PR)"
}
