using GSS.Application.DTOs;
using GSS.Application.Interfaces;
using GSS.Application.Options;
using GSS.Domain.Entities;
using GSS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace GSS.Application.Services;
public sealed class SessionService : ISessionService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemoryCache _cache;
    private readonly ILogger<SessionService> _logger;
    private readonly SessionCacheOptions _cacheOptions;

    public SessionService(IUnitOfWork unitOfWork, IMemoryCache cache, ILogger<SessionService> logger, IOptions<SessionCacheOptions> cacheOptions)
    {
        _unitOfWork = unitOfWork;
        _cache = cache;
        _logger = logger;
        _cacheOptions = cacheOptions.Value;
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
            await _unitOfWork.SessionRepository.AddAsync(session, cancellationToken);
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
        if (!Guid.TryParse(sessionId, out var id))
            return (null, false);

        var cacheKey = $"session:{sessionId}";
        if (_cache.TryGetValue<SessionDto>(cacheKey, out var cached))
        {
            return (cached, true);
        }

        var entity = await _unitOfWork.SessionRepository.GetByIdAsync(id, cancellationToken);

        if (entity is null) return (null, false);

        var dto = new SessionDto(entity.Id.ToString(), entity.PlayerId, entity.GameId, entity.CorrelationId, entity.StartedAtUtc, entity.Status.ToString());

        _cache.Set(cacheKey, dto, _cacheOptions.Ttl);

        return (dto, false);
    }
}
