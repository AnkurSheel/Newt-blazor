namespace NetWorthTracker.Business.Persistence;

public interface IUnitOfWork : IAsyncDisposable
{
    Task CommitAsync();
}
