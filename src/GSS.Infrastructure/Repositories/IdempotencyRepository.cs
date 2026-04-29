using GSS.Application.Interfaces;
using GSS.Domain.Entities;
using GSS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GSS.Infrastructure.Repositories;
public sealed class IdempotencyRepository : IIdempotencyRepository
{
    private readonly AppDbContext _db;

    public IdempotencyRepository(AppDbContext db) => _db = db;

    public async Task<IdempotencyRequest?> GetByKeyAsync(string key, CancellationToken cancellationToken = default) =>
        await _db.IdempotencyRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Key == key, cancellationToken);

    public async Task AddAsync(IdempotencyRequest request, CancellationToken cancellationToken = default)
    {
        await _db.IdempotencyRequests.AddAsync(request, cancellationToken);
    }

    public void Update(IdempotencyRequest request)
    {
        _db.IdempotencyRequests.Update(request);
    }

    public async Task<int> DeleteOlderThanAsync(DateTime cutoffTime, CancellationToken cancellationToken = default)
    {
        return await _db.IdempotencyRequests
            .Where(x => x.CreatedAtUtc < cutoffTime)
            .ExecuteDeleteAsync(cancellationToken);
    }
}