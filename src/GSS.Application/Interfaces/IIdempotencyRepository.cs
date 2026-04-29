using GSS.Domain.Entities;

namespace GSS.Application.Interfaces;
public interface IIdempotencyRepository
{
    Task<IdempotencyRequest?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
    Task AddAsync(IdempotencyRequest request, CancellationToken cancellationToken = default);
    void Update(IdempotencyRequest request);
    Task<int> DeleteOlderThanAsync(DateTime cutoffTime, CancellationToken cancellationToken = default);
}