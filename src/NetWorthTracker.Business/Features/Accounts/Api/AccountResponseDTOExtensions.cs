namespace NetWorthTracker.Business.Features.Accounts.Api;

public static class AccountResponseDTOExtensions
{
    public static bool IsOpenOn(this AccountResponseDTO account, DateOnly date)
    {
        return account.OpenDate <= date && (!account.ClosedDate.HasValue || account.ClosedDate.Value > date);
    }
}
