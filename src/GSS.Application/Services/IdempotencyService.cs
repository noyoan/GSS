using GSS.Application.Interfaces;
using GSS.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace GSS.Application.Services;
public sealed class IdempotencyService : IIdempotencyService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<IdempotencyService> _logger;

    public IdempotencyService(IUnitOfWork unitOfWork, ILogger<IdempotencyService> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<IdempotencyRequest?> GetByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.IdempotencyRepository.GetByKeyAsync(key, cancellationToken);
    }

    public async Task CreateAsync(IdempotencyRequest request, CancellationToken cancellationToken = default)
    {
        await _unitOfWork.IdempotencyRepository.AddAsync(request, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Created idempotency request {Id} for key {Key}", request.Id, request.Key);
    }

    public async Task UpdateResponseAsync(string key, string responseBody, int statusCode, CancellationToken cancellationToken = default)
    {
        var request = await GetByKeyAsync(key, cancellationToken);
        if (request == null)
        {
            _logger.LogWarning("Idempotency request for key {Key} not found for update", key);
            return;
        }

        request.ResponseBody = responseBody;
        request.StatusCode = statusCode;

        _unitOfWork.IdempotencyRepository.Update(request);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Updated idempotency request for key {Key} with response", key);
    }

    public async Task<int> PruneOldKeysAsync(TimeSpan lifetime, CancellationToken cancellationToken = default)
    {
        var cutoffTime = DateTime.UtcNow.Subtract(lifetime);
        var count = await _unitOfWork.IdempotencyRepository.DeleteOlderThanAsync(cutoffTime, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (count > 0)
        {
            _logger.LogInformation("Pruned {Count} idempotency keys older than {Lifetime}", count, lifetime);
        }

        return count;
    }
}