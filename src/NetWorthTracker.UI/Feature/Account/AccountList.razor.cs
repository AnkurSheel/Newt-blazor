using Microsoft.AspNetCore.Components;

using NetWorthTracker.Business.Features.Accounts.Api;

namespace NetWorthTracker.UI.Feature.Account;

public partial class AccountList
{
    private static readonly AccountFilter[] Filters = Enum.GetValues<AccountFilter>()
        .Except(new[] { AccountFilter.DoNotUse })
        .ToArray();

    private IReadOnlyList<AccountResponseDTO> _accounts = new List<AccountResponseDTO>();
    private DateOnly _currentMonth;
    private AccountFilter _filterStatus = AccountFilter.Active;
    private bool _isOpen;

    [Inject]
    private TimeProvider Clock { get; set; } = null!;

    [Inject]
    private IAccountService AccountService { get; set; } = null!;

    private bool ShowClosedDateColumn => _filterStatus != AccountFilter.Active;

    private static string FormatClosedDate(AccountResponseDTO account)
    {
        return account.ClosedDate?.ToString("MMM yyyy") ?? "";
    }

    private async Task Refresh()
    {
        await LoadAccountsAsync();
    }

    private string GetFilterClass(AccountFilter filter)
    {
        return _filterStatus == filter
            ? "bg-background-interactive text-foreground-inverse shadow-sm border border-outline-strong/50"
            : "text-foreground-muted hover:text-foreground-secondary hover:bg-background-page/50";
    }

    private bool IsClosed(AccountResponseDTO account)
    {
        return account.IsClosedOn(_currentMonth);
    }

    private static string FormatOpenDate(AccountResponseDTO account)
    {
        return account.OpenDate.ToString("MMM yyyy");
    }

    private void OpenAddAccount()
    {
        _isOpen = true;
    }

    private async Task SelectFilterAsync(AccountFilter filterStatus)
    {
        _filterStatus = filterStatus;
        await LoadAccountsAsync();
    }

    protected override async Task OnInitializedAsync()
    {
        await LoadAccountsAsync();
    }

    private async Task LoadAccountsAsync()
    {
        var localNow = Clock.GetLocalNow();
        _currentMonth = new DateOnly(localNow.Year, localNow.Month, 1);
        _accounts = _filterStatus switch
        {
            AccountFilter.Active => await AccountService.GetActiveAccountsAsync(_currentMonth),
            AccountFilter.Closed => await AccountService.GetClosedAccountsAsync(_currentMonth),
            _ => await AccountService.GetAccountsAsync(_currentMonth)
        };
    }
}
