using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Persistence;
using NetWorthTracker.Business.Results;

namespace NetWorthTracker.Business.Features.MonthlyBalances.Internal;

internal sealed class MonthlyBalancePersistenceService : IMonthlyBalancePersistenceService
{
    private readonly IMonthlyBalanceRepository _repository;
    private readonly IAccountQueryService _accounts;

    public MonthlyBalancePersistenceService(IMonthlyBalanceRepository repository, IAccountQueryService accounts)
    {
        _repository = repository;
        _accounts = accounts;
    }

    public async Task<Result> AddMonthlyBalanceAsync(MonthlyBalanceCreateDTO monthlyBalanceCreateDto)
    {
        var monthDate = new DateOnly(
            monthlyBalanceCreateDto.BalanceDate.Year,
            monthlyBalanceCreateDto.BalanceDate.Month,
            1);
        var account = await _accounts.GetAccountByIdAsync(monthlyBalanceCreateDto.AccountId);
        if (account == null || !account.IsOpenOn(monthDate))
        {
            return Result.Failure(MonthlyBalanceErrors.AccountNotEligible);
        }

        var monthlyBalanceAlreadyExist = await DoesMonthlyBalanceAlreadyExist(
            monthlyBalanceCreateDto.AccountId,
            monthDate);

        if (monthlyBalanceAlreadyExist)
        {
            return Result.Failure(MonthlyBalanceErrors.DuplicateBalance);
        }

        try
        {
            await _repository.AddAsync(
                new MonthlyBalanceCreateDTO(
                    monthlyBalanceCreateDto.AccountId,
                    monthDate,
                    monthlyBalanceCreateDto.Amount));

            return Result.Success();
        }
        catch (DuplicateMonthlyBalanceException)
        {
            return Result.Failure(MonthlyBalanceErrors.DuplicateBalance);
        }
    }

    private async Task<bool> DoesMonthlyBalanceAlreadyExist(int accountId, DateOnly selectedDate)
    {
        var monthlyBalance = await _repository.GetBalanceForMonthAsync(accountId, selectedDate);

        return monthlyBalance != null;
    }
}
