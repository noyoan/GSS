namespace GSS.Application.Interfaces;
public interface IUnitOfWork
{
    ISessionRepository SessionRepository { get; }
    IIdempotencyRepository IdempotencyRepository { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}