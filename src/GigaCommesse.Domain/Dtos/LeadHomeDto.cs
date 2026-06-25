namespace GigaCommesse.Domain.Dtos;

// ── rs1 metriche ─────────────────────────────────────────────────────────────

public sealed class LeadHomeMetricheDto
{
    public int Aperti    { get; set; }
    public int Caldi     { get; set; }
    public int Tiepidi   { get; set; }
    public int Freddi    { get; set; }
    public int DaLanding { get; set; }
}

// ── rs2 "da fare oggi" ───────────────────────────────────────────────────────

public sealed class LeadHomeDafareDto
{
    public int      LeadId            { get; set; }
    public string   Nominativo        { get; set; } = "";
    public string?  ProssimoPasso     { get; set; }
    public string?  Temperatura       { get; set; }
    public string?  TempColore        { get; set; }
    public bool     HaConversazioneAI { get; set; }
    public int?     OperatoreId       { get; set; }
    public string?  Operatore         { get; set; }
}

// ── rs3 "si raffreddano" ─────────────────────────────────────────────────────

public sealed class LeadHomeRaffreddiDto
{
    public int     LeadId        { get; set; }
    public string  Nominativo    { get; set; } = "";
    public string? Temperatura   { get; set; }
    public int     GiorniFermo   { get; set; }
    public string? ProssimoPasso { get; set; }
}

// ── rs4 "hanno risposto" ─────────────────────────────────────────────────────

public sealed class LeadHomeRispostoDto
{
    public int      LeadId         { get; set; }
    public string   Nominativo     { get; set; } = "";
    public DateTime? UltimaRisposta { get; set; }
}

// ── Contenitore aggregato (4 rs) ─────────────────────────────────────────────

public sealed class LeadHomeDto
{
    public LeadHomeMetricheDto                  Metriche       { get; init; } = new();
    public IReadOnlyList<LeadHomeDafareDto>     DaFare         { get; init; } = [];
    public IReadOnlyList<LeadHomeRaffreddiDto>  Raffreddi      { get; init; } = [];
    public IReadOnlyList<LeadHomeRispostoDto>   HannoRisposto  { get; init; } = [];
}
