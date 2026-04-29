using GSS.Domain.Entities;

namespace GSS.Application.Interfaces;
public interface ISessionRepository
{
    Task<Session?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Session?> GetActiveByPlayerAndGameAsync(string playerId, string gameId, CancellationToken cancellationToken = default);
    Task<Session?> GetFirstOrDefaultAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Session session, CancellationToken cancellationToken = default);
    Task RemoveAsync(Session session, CancellationToken cancellationToken = default);
}