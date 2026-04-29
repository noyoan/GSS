using GSS.Domain.Entities;

namespace GSS.Application.Interfaces;
public interface IIdempotencyService
{
    Task<IdempotencyRequest?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
    Task CreateAsync(IdempotencyRequest request, CancellationToken cancellationToken = default);
    Task UpdateResponseAsync(string key, string responseBody, int statusCode, CancellationToken cancellationToken = default);
    Task<int> PruneOldKeysAsync(TimeSpan lifetime, CancellationToken cancellationToken = default);
}