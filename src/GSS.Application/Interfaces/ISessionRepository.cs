using GSS.Domain.Entities;

namespace GSS.Application.Interfaces;
public interface ISessionRepository
{
    Task<Session?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Session?> GetActiveByPlayerAndGameAsync(string playerId, string gameId, CancellationToken cancellationToken = default);
    void Add(Session session);
    void Remove(Session session);
}