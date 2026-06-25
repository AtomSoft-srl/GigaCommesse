namespace GigaCommesse.Domain.Dtos;

public sealed class PolicyAuthDto
{
    public string  LivelloEffettivo { get; set; } = "";
    public string? LivelloNome      { get; set; }
    public int     Peso             { get; set; }
    public string? Origine          { get; set; }
    public string? PavimentoAdmin   { get; set; }
    public string? Forzatura        { get; set; }
}
