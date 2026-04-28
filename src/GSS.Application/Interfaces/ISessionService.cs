using GSS.Application.DTOs;

namespace GSS.Application.Interfaces;
public interface ISessionService
{
    Task<StartSessionResponse> StartSessionAsync(StartSessionRequest request, string correlationId, CancellationToken cancellationToken = default);
    Task<(SessionDto? Session, bool CacheHit)> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default);
    Task<PerfTestResult> PerfTestAsync(int iterations, CancellationToken cancellationToken = default);
}
