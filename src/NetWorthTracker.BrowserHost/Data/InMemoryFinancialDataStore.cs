using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;

namespace NetWorthTracker.BrowserHost.Data;

internal sealed class InMemoryFinancialDataStore
{
    private readonly object _sync = new();
    private readonly List<AccountResponseDTO> _accounts;
    private readonly Dictionary<(int AccountId, DateOnly MonthDate), decimal> _balances;
    private int _nextAccountId;

    public InMemoryFinancialDataStore(DateOnly currentMonth)
    {
        var previousMonth = currentMonth.AddMonths(-1);
        var nextMonth = currentMonth.AddMonths(1);
        _accounts =
        [
            new AccountResponseDTO
            {
                Id = 1,
                Name = "Everyday Checking",
                Type = AccountType.ASSET,
                OpenDate = currentMonth.AddYears(-1)
            },
            new AccountResponseDTO
            {
                Id = 2,
                Name = "Credit Card",
                Type = AccountType.LIABILITY,
                OpenDate = currentMonth.AddYears(-1)
            },
            new AccountResponseDTO
            {
                Id = 3,
                Name = "Savings",
                Type = AccountType.ASSET,
                OpenDate = currentMonth.AddMonths(-6)
            },
            new AccountResponseDTO
            {
                Id = 4,
                Name = "Closed Account",
                Type = AccountType.ASSET,
                OpenDate = currentMonth.AddYears(-1),
                ClosedDate = currentMonth
            },
            new AccountResponseDTO
            {
                Id = 5,
                Name = "Future Account",
                Type = AccountType.ASSET,
                OpenDate = currentMonth.AddMonths(1)
            }
        ];
        _nextAccountId = _accounts.Max(account => account.Id) + 1;
        _balances = new Dictionary<(int AccountId, DateOnly MonthDate), decimal>
        {
            [(1, previousMonth)] = 900m,
            [(1, currentMonth)] = 1000m,
            [(1, nextMonth)] = 1100m,
            [(2, previousMonth)] = 120m,
            [(2, currentMonth)] = 100m
        };
    }

    public IReadOnlyList<AccountResponseDTO> GetAccounts(DateOnly selectedDate)
    {
        var monthDate = FirstOfMonth(selectedDate);
        lock (_sync)
        {
            return _accounts
                .OrderBy(account => account.Id)
                .Select(account => account with
                {
                    BalanceOnDate = _balances.TryGetValue((account.Id, monthDate), out var balance)
                        ? balance
                        : null
                })
                .ToArray();
        }
    }

    public AccountResponseDTO? GetAccount(int accountId, DateOnly selectedDate)
    {
        return GetAccounts(selectedDate).SingleOrDefault(account => account.Id == accountId);
    }

    public void AddAccount(AccountCreateDTO account)
    {
        lock (_sync)
        {
            if (_accounts.Any(existingAccount =>
                    string.Equals(existingAccount.Name, account.Name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new DuplicateAccountException();
            }

            _accounts.Add(new AccountResponseDTO
            {
                Id = _nextAccountId++,
                Name = account.Name,
                Type = account.Type,
                OpenDate = FirstOfMonth(account.OpenDate),
                ClosedDate = account.ClosedDate.HasValue ? FirstOfMonth(account.ClosedDate.Value) : null
            });
        }
    }

    public decimal? GetBalance(int accountId, DateOnly monthDate)
    {
        lock (_sync)
        {
            return _balances.TryGetValue((accountId, FirstOfMonth(monthDate)), out var balance)
                ? balance
                : null;
        }
    }

    public void AddBalance(MonthlyBalanceCreateDTO balance)
    {
        lock (_sync)
        {
            var monthDate = FirstOfMonth(balance.BalanceDate);
            if (!_accounts.Any(account => account.Id == balance.AccountId))
            {
                throw new InvalidOperationException($"Account {balance.AccountId} does not exist.");
            }

            if (!_balances.TryAdd((balance.AccountId, monthDate), balance.Amount))
            {
                throw new DuplicateMonthlyBalanceException(
                    new InvalidOperationException("The account already has a balance for this month."));
            }
        }
    }

    public MonthlySummaryDTO? GetMonthlySummary(DateOnly selectedDate)
    {
        var monthDate = FirstOfMonth(selectedDate);
        lock (_sync)
        {
            var balances = GetEligibleBalances(monthDate);
            if (balances.Count == 0)
            {
                return null;
            }

            return CreateMonthlySummary(monthDate, balances);
        }
    }

    public IReadOnlyList<MonthlySummaryDTO> GetMonthlySummaries(DateOnly selectedDate)
    {
        var monthDate = FirstOfMonth(selectedDate);
        lock (_sync)
        {
            return _balances.Keys
                .Where(balance => balance.MonthDate <= monthDate)
                .Select(balance => balance.MonthDate)
                .Distinct()
                .Order()
                .Select(summaryDate => (summaryDate, balances: GetEligibleBalances(summaryDate)))
                .Where(summary => summary.balances.Count > 0)
                .Select(summary => CreateMonthlySummary(summary.summaryDate, summary.balances))
                .ToArray();
        }
    }

    public IReadOnlyList<MonthlySummaryDTO> GetYearlySummaries(DateOnly selectedDate)
    {
        return GetMonthlySummaries(selectedDate)
            .GroupBy(summary => summary.SelectedDate.Year)
            .Select(summaries => summaries.Last())
            .ToArray();
    }

    private List<(AccountType Type, decimal Amount)> GetEligibleBalances(DateOnly monthDate)
    {
        return _balances
            .Where(balance => balance.Key.MonthDate == monthDate)
            .Join(
                _accounts,
                balance => balance.Key.AccountId,
                account => account.Id,
                (balance, account) => (account, balance.Value))
            .Where(item => item.account.OpenDate <= monthDate
                           && (!item.account.ClosedDate.HasValue || item.account.ClosedDate.Value > monthDate))
            .Select(item => (item.account.Type, item.Value))
            .ToList();
    }

    private static MonthlySummaryDTO CreateMonthlySummary(
        DateOnly monthDate,
        IReadOnlyList<(AccountType Type, decimal Amount)> balances)
    {
        return new MonthlySummaryDTO(
            monthDate,
            balances.Where(balance => balance.Type == AccountType.ASSET).Sum(balance => balance.Amount),
            balances.Where(balance => balance.Type == AccountType.LIABILITY).Sum(balance => balance.Amount));
    }

    private static DateOnly FirstOfMonth(DateOnly date)
    {
        return new DateOnly(date.Year, date.Month, 1);
    }
}
