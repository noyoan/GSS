namespace GSS.Application.Interfaces;
public interface IUnitOfWork
{
    ISessionRepository SessionRepository { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}