using GSS.Application.Interfaces;
using GSS.Domain.Entities;
using GSS.Domain.Enums;
using GSS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GSS.Infrastructure.Repositories;
public sealed class SessionRepository : ISessionRepository
{
    private readonly AppDbContext _db;
    public SessionRepository(AppDbContext db) => _db = db;

    public async Task<Session?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _db.Sessions
        .AsNoTracking()
        .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<Session?> GetActiveByPlayerAndGameAsync(string playerId, string gameId, CancellationToken cancellationToken = default) =>
        await _db.Sessions
        .AsNoTracking()
        .FirstOrDefaultAsync(s => s.PlayerId == playerId && s.GameId == gameId && s.Status == SessionStatus.Active, cancellationToken);

    public void Add(Session session)
    {
        _db.Sessions.Add(session);
    }

    public void Remove(Session session)
    {
        _db.Sessions.Remove(session);
    }
}
