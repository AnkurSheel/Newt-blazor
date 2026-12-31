using NetWorthTracker.Business.Results;

namespace NetWorthTracker.Business.Features.Accounts.Api;

public static class AccountErrors
{
    public static Error DuplicateName { get; } = new("Accounts.DuplicateName", "This account has already been added.");

    public static Error InvalidName { get; } = new("Accounts.InvalidName", "Account name is required.");

    public static Error ClosureUnavailable { get; } = new(
        "Accounts.ClosureUnavailable",
        "This account cannot be closed for the selected month. Refresh and try again.");

    public static Error InvalidDates { get; } =
        new("Accounts.InvalidDates", "The closing month must be after the opening month.");
}
