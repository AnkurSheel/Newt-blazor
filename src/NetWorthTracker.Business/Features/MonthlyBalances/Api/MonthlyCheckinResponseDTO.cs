using NetWorthTracker.Business.Features.Accounts.Api;

namespace NetWorthTracker.Business.Features.MonthlyBalances.Api;

public sealed record MonthlyCheckinResponseDTO(
    int AccountId,
    string Name,
    AccountType Type,
    decimal? BalanceOnDate);
