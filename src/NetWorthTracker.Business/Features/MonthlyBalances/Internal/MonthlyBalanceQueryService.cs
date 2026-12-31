using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Persistence;

namespace NetWorthTracker.Business.Features.MonthlyBalances.Internal;

internal sealed class MonthlyBalanceQueryService : IMonthlyBalanceQueryService
{
    private readonly IMonthlyBalanceRepository _repository;
    private readonly IAccountQueryService _accounts;

    public MonthlyBalanceQueryService(IMonthlyBalanceRepository repository, IAccountQueryService accounts)
    {
        _repository = repository;
        _accounts = accounts;
    }

    public async Task<IReadOnlyList<MonthlyCheckinResponseDTO>> GetMonthlyBalancesForMonthAsync(DateOnly monthDate)
    {
        IReadOnlyList<AccountResponseDTO> allAccounts = await _accounts.GetAccountsAsync();
        List<AccountResponseDTO> activeAccounts = allAccounts.Where(account => account.IsOpenOn(monthDate))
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

    public Task<decimal?> GetBalanceForMonthAsync(int accountId, DateOnly monthDate)
    {
        return _repository.GetBalanceForMonthAsync(accountId, monthDate);
    }

    public Task<DateOnly?> GetLastBalanceMonthAsync(int accountId)
    {
        return _repository.GetLastBalanceMonthAsync(accountId);
    }
}
