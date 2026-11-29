using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Results;

namespace NetWorthTracker.Stories.Services;

internal sealed class AccountStoryService : IAccountService
{
    private static readonly IReadOnlyList<AccountResponseDTO> ActiveAccounts =
    [
        new() { Id = 1, Name = "Everyday account", Type = AccountType.ASSET, OpenDate = new(2022, 1, 1), BalanceOnDate = 100_000m },
        new() { Id = 2, Name = "Savings account", Type = AccountType.ASSET, OpenDate = new(2023, 1, 1), BalanceOnDate = 25_000m },
        new() { Id = 3, Name = "Cash account", Type = AccountType.ASSET, OpenDate = new(2024, 1, 1), BalanceOnDate = 0m },
        new() { Id = 4, Name = "Investment account", Type = AccountType.ASSET, OpenDate = new(2025, 1, 1) },
        new() { Id = 5, Name = "Home loan", Type = AccountType.LIABILITY, OpenDate = new(2022, 1, 1), BalanceOnDate = 42_000m }
    ];
    private static readonly IReadOnlyList<AccountResponseDTO> ClosedAccounts =
    [
        new() { Id = 6, Name = "Former savings account", Type = AccountType.ASSET, OpenDate = new(2022, 1, 1), ClosedDate = new(2025, 12, 1) }
    ];
    private static readonly IReadOnlyList<AccountResponseDTO> AllAccounts = [.. ActiveAccounts, .. ClosedAccounts];

    public bool Empty { get; set; }

    public Task<IReadOnlyList<AccountResponseDTO>> GetAccountsAsync(DateOnly selectedDate) =>
        Task.FromResult(Empty ? (IReadOnlyList<AccountResponseDTO>)[] : AllAccounts);

    public Task<IReadOnlyList<AccountResponseDTO>> GetActiveAccountsAsync(DateOnly selectedDate) =>
        Task.FromResult(Empty ? (IReadOnlyList<AccountResponseDTO>)[] : ActiveAccounts);

    public Task<IReadOnlyList<AccountResponseDTO>> GetClosedAccountsAsync(DateOnly selectedDate) =>
        Task.FromResult(Empty ? (IReadOnlyList<AccountResponseDTO>)[] : ClosedAccounts);

    public Task<Result> AddAccountAsync(AccountCreateDTO account) =>
        throw new NotSupportedException("Account creation is not supported in this story fixture.");

    public Task<bool> IsAccountActive(int accountId, DateOnly selectedDate) =>
        throw new NotSupportedException("Account data is not provided by this story fixture.");
}
