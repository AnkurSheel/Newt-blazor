using Microsoft.EntityFrameworkCore.Storage;

using NetWorthTracker.Business.Persistence;

namespace NetWorthTracker.Data;

internal sealed class UnitOfWork : IUnitOfWork
{
    private readonly IDbContextTransaction _transaction;

    public UnitOfWork(AppDbContext dbContext, IDbContextTransaction transaction)
    {
        DbContext = dbContext;
        _transaction = transaction;
    }

    private AppDbContext DbContext { get; }

    internal static AppDbContext GetContext(IUnitOfWork unitOfWork)
    {
        var work = unitOfWork as UnitOfWork;
        if (work == null)
        {
            throw new ArgumentException("Expected a unit of work created by UnitOfWorkFactory.", nameof(unitOfWork));
        }

        return work.DbContext;
    }

    public Task CommitAsync()
    {
        return _transaction.CommitAsync();
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _transaction.DisposeAsync();
        }
        finally
        {
            await DbContext.DisposeAsync();
        }
    }
}
