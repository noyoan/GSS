using GSS.Domain.Enums;

namespace GSS.Domain.Entities;
public sealed class Session
{
    public Guid Id { get; set; }
    public string PlayerId { get; set; } = null!;
    public string GameId { get; set; } = null!;
    public string CorrelationId { get; set; } = null!;
    public SessionStatus Status { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime LastModifiedAtUtc { get; set; }
}
