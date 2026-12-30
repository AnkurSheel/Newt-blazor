namespace NetWorthTracker.Business.Persistence;

public interface IUnitOfWorkFactory
{
    Task<IUnitOfWork> BeginAsync();
}
