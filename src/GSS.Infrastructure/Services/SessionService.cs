using GSS.Application.DTOs;
using GSS.Application.Interfaces;
using GSS.Domain.Entities;
using GSS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace GSS.Infrastructure.Services;
public sealed class SessionService : ISessionService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemoryCache _cache;
    private readonly ILogger<SessionService> _logger;
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(60);

    public SessionService(IUnitOfWork unitOfWork, IMemoryCache cache, ILogger<SessionService> logger)
    {
        _unitOfWork = unitOfWork;
        _cache = cache;
        _logger = logger;
    }

    public async Task<StartSessionResponse> StartSessionAsync(StartSessionRequest request, string correlationId, CancellationToken cancellationToken = default)
    {
        var sessionId = Guid.NewGuid(); 
        var now = DateTime.UtcNow;

        var session = new Session
        {
            Id = sessionId,
            PlayerId = request.PlayerId,
            GameId = request.GameId,
            CorrelationId = correlationId,
            Status = SessionStatus.Active,
            StartedAtUtc = now,
            LastModifiedAtUtc = now
        };

        try
        {
            _unitOfWork.SessionRepository.Add(session);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Session creation conflict for PlayerId {PlayerId} GameId {GameId}", request.PlayerId, request.GameId);
            var existing = await _unitOfWork.SessionRepository.GetActiveByPlayerAndGameAsync(request.PlayerId, request.GameId, cancellationToken);

            if (existing is not null)
            {
                return new StartSessionResponse(existing.Id.ToString(), existing.StartedAtUtc, existing.Status.ToString(), existing.CorrelationId);
            }

            throw; 
        }

        _logger.LogInformation("Started session {SessionId} for Player {PlayerId} Game {GameId}", sessionId, request.PlayerId, request.GameId);

        return new StartSessionResponse(sessionId.ToString(), now, session.Status.ToString(), correlationId);
    }

    public async Task<(SessionDto? Session, bool CacheHit)> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"session:{sessionId}";
        if (_cache.TryGetValue<SessionDto>(cacheKey, out var cached))
        {
            return (cached, true);
        }

        if (!Guid.TryParse(sessionId, out var id))
            return (null, false);

        var entity = await _unitOfWork.SessionRepository.GetByIdAsync(id, cancellationToken);

        if (entity is null) return (null, false);

        var dto = new SessionDto(entity.Id.ToString(), entity.PlayerId, entity.GameId, entity.Status.ToString(), entity.StartedAtUtc, entity.LastModifiedAtUtc, entity.CorrelationId);

        _cache.Set(cacheKey, dto, CacheTtl);

        return (dto, false);
    }

    public async Task<PerfTestResult> PerfTestAsync(int iterations, CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();

        var tempSession = new Session
        {
            Id = Guid.NewGuid(),
            PlayerId = "perf-player",
            GameId = "perf-game",
            CorrelationId = Guid.NewGuid().ToString(),
            Status = SessionStatus.Active,
            StartedAtUtc = DateTime.UtcNow,
            LastModifiedAtUtc = DateTime.UtcNow
        };

        _unitOfWork.SessionRepository.Add(tempSession);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        for (int i = 0; i < iterations; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _ = await GetSessionAsync(tempSession.Id.ToString(), cancellationToken);
        }

        sw.Stop();

        var elapsed = sw.ElapsedMilliseconds;
        var average = iterations == 0 ? 0 : (double)elapsed / iterations;

        _unitOfWork.SessionRepository.Remove(tempSession);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new PerfTestResult(iterations, elapsed, average);
    }
}
