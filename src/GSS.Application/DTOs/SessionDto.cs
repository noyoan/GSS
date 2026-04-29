namespace GSS.Application.DTOs;
public sealed record SessionDto(string SessionId, string PlayerId, string GameId, string CorrelationId, DateTime StartedAtUtc, string Status);
