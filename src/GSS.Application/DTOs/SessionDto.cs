namespace GSS.Application.DTOs;
public sealed record SessionDto(string SessionId, string PlayerId, string GameId, string Status, DateTime StartedAtUtc, DateTime LastModifiedAtUtc, string CorrelationId);
