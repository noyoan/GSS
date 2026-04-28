namespace GSS.Application.DTOs;
public sealed record StartSessionResponse(string SessionId, DateTime StartedAt, string Status, string CorrelationId);
