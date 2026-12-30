using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.Accounts.Persistence;
using NetWorthTracker.Business.Persistence;
using NetWorthTracker.Business.Results;

namespace NetWorthTracker.Business.Features.Accounts.Internal;

internal sealed class AccountPersistenceService : IAccountPersistenceService
{
    private readonly IAccountRepository _repository;
    private readonly IAccountClosureQueryService _closureQueries;
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;

    public AccountPersistenceService(
        IAccountRepository repository,
        IAccountClosureQueryService closureQueries,
        IUnitOfWorkFactory unitOfWorkFactory
    )
    {
        _repository = repository;
        _closureQueries = closureQueries;
        _unitOfWorkFactory = unitOfWorkFactory;
    }

    public async Task<Result> AddAccountAsync(AccountCreateDTO account)
    {
        var validationError = ValidateAccount(account);
        if (validationError != null)
        {
            return Result.Failure(validationError);
        }

        try
        {
            await _repository.AddAsync(account);

            return Result.Success();
        }
        catch (DuplicateAccountException)
        {
            return Result.Failure(AccountErrors.DuplicateName);
        }
    }

    public async Task<Result> CloseAccountAsync(int accountId, DateOnly month)
    {
        var closingMonth = new DateOnly(month.Year, month.Month, 1);
        // Reserve the SQLite writer before reading eligibility.
        await using var unitOfWork = await _unitOfWorkFactory.BeginAsync();
        var eligibility = await _closureQueries.GetAccountClosureEligibilityAsync(accountId);
        if (eligibility == null || !eligibility.Allows(closingMonth))
        {
            return Result.Failure(AccountErrors.ClosureUnavailable);
        }

        if (!await _repository.TryCloseAsync(unitOfWork, accountId, closingMonth))
        {
            return Result.Failure(AccountErrors.ClosureUnavailable);
        }

        await unitOfWork.CommitAsync();

        return Result.Success();
    }

    private static Error? ValidateAccount(AccountCreateDTO account)
    {
        if (string.IsNullOrWhiteSpace(account.Name))
        {
            return AccountErrors.InvalidName;
        }

        if (!IsClosingMonthAfterOpenMonth(account))
        {
            return AccountErrors.InvalidDates;
        }

        return null;
    }

    private static bool IsClosingMonthAfterOpenMonth(AccountCreateDTO account)
    {
        if (!account.ClosedDate.HasValue)
        {
            return true;
        }

        var openingMonth = new DateOnly(account.OpenDate.Year, account.OpenDate.Month, 1);
        var closingDate = account.ClosedDate.Value;
        var closingMonth = new DateOnly(closingDate.Year, closingDate.Month, 1);

        return closingMonth > openingMonth;
    }
}
