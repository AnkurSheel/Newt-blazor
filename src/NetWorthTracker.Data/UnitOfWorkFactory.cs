using Microsoft.EntityFrameworkCore;

using NetWorthTracker.Business.Persistence;

namespace NetWorthTracker.Data;

public sealed class UnitOfWorkFactory : IUnitOfWorkFactory
{
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;

    public UnitOfWorkFactory(IDbContextFactory<AppDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task<IUnitOfWork> BeginAsync()
    {
        var dbContext = await _dbContextFactory.CreateDbContextAsync();
        try
        {
            var transaction = await dbContext.Database.BeginTransactionAsync();

            return new UnitOfWork(dbContext, transaction);
        }
        catch
        {
            await dbContext.DisposeAsync();

            throw;
        }
    }
}
