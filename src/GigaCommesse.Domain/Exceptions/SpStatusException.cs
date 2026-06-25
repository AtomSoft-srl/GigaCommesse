namespace GigaCommesse.Domain.Exceptions;

public sealed class SpStatusException : Exception
{
    public int Status { get; }

    public SpStatusException(int status, string? messaggio)
        : base(messaggio ?? $"Errore stored procedure (status {status})")
        => Status = status;
}
