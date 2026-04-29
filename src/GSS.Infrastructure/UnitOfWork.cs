using GSS.Application.Interfaces;
using GSS.Infrastructure.Persistence;
using GSS.Infrastructure.Repositories;

namespace GSS.Infrastructure;
public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;
    private ISessionRepository? _sessionRepository;
    private IIdempotencyRepository? _idempotencyRepository;

    public UnitOfWork(AppDbContext db)
    {
        _db = db;
    }

    public ISessionRepository SessionRepository => _sessionRepository ??= new SessionRepository(_db);
    public IIdempotencyRepository IdempotencyRepository => _idempotencyRepository ??= new IdempotencyRepository(_db);

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _db.SaveChangesAsync(cancellationToken);
    }
}