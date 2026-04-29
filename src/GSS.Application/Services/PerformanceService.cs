using GSS.Application.DTOs;
using GSS.Application.Interfaces;
using GSS.Domain.Entities;
using GSS.Domain.Enums;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace GSS.Application.Services;
public sealed class PerformanceService : IPerformanceService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemoryCache _cache;
    private readonly ILogger<PerformanceService> _logger;
    private readonly ISessionService _sessionService;

    public PerformanceService(IUnitOfWork unitOfWork, IMemoryCache cache, ILogger<PerformanceService> logger, ISessionService sessionService)
    {
        _unitOfWork = unitOfWork;
        _cache = cache;
        _logger = logger;
        _sessionService = sessionService;
    }

    public async Task<PerfTestResult> PerfTestAsync(int iterations, CancellationToken cancellationToken = default)
    {
        bool seeded = false;
        Session? tempSession = null;
        Guid targetId;

        var existing = await _unitOfWork.SessionRepository.GetFirstOrDefaultAsync(cancellationToken);
        if (existing == null)
        {
            tempSession = new Session
            {
                Id = Guid.NewGuid(),
                PlayerId = "perf-player",
                GameId = "perf-game",
                CorrelationId = Guid.NewGuid().ToString(),
                Status = SessionStatus.Active,
                StartedAtUtc = DateTime.UtcNow,
                LastModifiedAtUtc = DateTime.UtcNow
            };

            await _unitOfWork.SessionRepository.AddAsync(tempSession, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            seeded = true;
            targetId = tempSession.Id;
        }
        else
        {
            targetId = existing.Id;
        }

        var sw = Stopwatch.StartNew();

        for (int i = 0; i < iterations; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _ = await _sessionService.GetSessionAsync(targetId.ToString(), cancellationToken);
        }

        sw.Stop();

        var elapsed = sw.ElapsedMilliseconds;
        var average = iterations == 0 ? 0 : (double)elapsed / iterations;

        if (seeded && tempSession != null)
        {
            await _unitOfWork.SessionRepository.RemoveAsync(tempSession, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return new PerfTestResult(iterations, elapsed, average);
    }
}