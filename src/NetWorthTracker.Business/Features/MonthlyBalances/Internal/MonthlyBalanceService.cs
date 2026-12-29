using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Persistence;
using NetWorthTracker.Business.Results;

namespace NetWorthTracker.Business.Features.MonthlyBalances.Internal;

internal sealed class MonthlyBalanceService : IMonthlyBalanceService
{
    private readonly IAccountService _accountService;
    private readonly IMonthlyBalanceRepository _repository;

    public MonthlyBalanceService(IMonthlyBalanceRepository repository, IAccountService accountService)
    {
        _repository = repository;
        _accountService = accountService;
    }

    public async Task<Result> AddMonthlyBalanceAsync(MonthlyBalanceCreateDTO monthlyBalanceCreateDto)
    {
        var monthDate = new DateOnly(
            monthlyBalanceCreateDto.BalanceDate.Year,
            monthlyBalanceCreateDto.BalanceDate.Month,
            1);
        var account = await _accountService.GetAccountByIdAsync(monthlyBalanceCreateDto.AccountId);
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

    public async Task<IReadOnlyList<MonthlyCheckinResponseDTO>> GetMonthlyBalancesForMonthAsync(DateOnly monthDate)
    {
        IReadOnlyList<AccountResponseDTO> accounts = await _accountService.GetAccountsAsync();
        List<AccountResponseDTO> activeAccounts = accounts.Where(account => account.IsOpenOn(monthDate))
            .ToList();

        if (activeAccounts.Count == 0)
        {
            return [];
        }

        IReadOnlyList<MonthlyBalanceRow> rows = await _repository.GetBalancesForMonthAsync(monthDate);
        Dictionary<int, decimal> balances = rows.ToDictionary(row => row.AccountId, row => row.Amount);

        return activeAccounts.Select(account => new MonthlyCheckinResponseDTO(
                account.Id,
                account.Name,
                account.Type,
                balances.TryGetValue(account.Id, out var amount) ? amount : null))
            .ToList();
    }

    public async Task<decimal?> GetBalanceForMonthAsync(int accountId, DateOnly monthDate)
    {
        return await _repository.GetBalanceForMonthAsync(accountId, monthDate);
    }

    private async Task<bool> DoesMonthlyBalanceAlreadyExist(int accountId, DateOnly selectedDate)
    {
        var monthlyBalance = await GetBalanceForMonthAsync(accountId, selectedDate);

        return monthlyBalance != null;
    }
}
