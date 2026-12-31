using NetWorthTracker.Business.Features.Accounts.Api;

namespace NetWorthTracker.UI.Feature.Account;

public partial class AccountList
{
    private static readonly AccountFilter[] Filters = Enum.GetValues<AccountFilter>()
        .Except(new[] { AccountFilter.DoNotUse })
        .ToArray();

    private readonly IAccountQueryService _accountService;
    private IReadOnlyList<AccountResponseDTO> _accounts = [];
    private IReadOnlyList<AccountResponseDTO> _filteredAccounts = [];
    private AccountFilter _filterStatus = AccountFilter.Active;
    private bool _isOpen;
    private AccountResponseDTO? _accountToClose;
    private string? _notice;

    public AccountList(IAccountQueryService accountService)
    {
        _accountService = accountService;
    }

    private bool ShowActionsColumn => _filterStatus != AccountFilter.Closed;

    private bool ShowClosedDateColumn => _filterStatus != AccountFilter.Active;

    private void ShowCloseAccountModal(AccountResponseDTO account)
    {
        _accountToClose = account;
    }

    private void DismissCloseAccountModal()
    {
        _accountToClose = null;
    }

    private void DismissNotice()
    {
        _notice = null;
    }

    private async Task AccountClosedAsync()
    {
        _notice = $"{_accountToClose!.Name} closed";
        _accountToClose = null;
        await LoadAccountsAsync();
    }

    private void ViewClosed()
    {
        _notice = null;
        SelectFilter(AccountFilter.Closed);
    }

    private static string FormatClosedDate(AccountResponseDTO account)
    {
        return account.ClosedDate?.ToString("MMM yyyy") ?? "";
    }

    private string GetFilterClass(AccountFilter filter)
    {
        return _filterStatus == filter
            ? "bg-background-interactive text-foreground shadow-sm border border-outline-strong/50"
            : "text-foreground-muted hover:text-foreground-secondary hover:bg-background-page/50";
    }

    private static string FormatOpenDate(AccountResponseDTO account)
    {
        return account.OpenDate.ToString("MMM yyyy");
    }

    private void OpenAddAccount()
    {
        _isOpen = true;
    }

    protected override Task OnInitializedAsync()
    {
        return LoadAccountsAsync();
    }

    private async Task LoadAccountsAsync()
    {
        _accounts = await _accountService.GetAccountsAsync();
        SelectFilter(_filterStatus);
    }

    private void SelectFilter(AccountFilter filterStatus)
    {
        _filterStatus = filterStatus;
        _filteredAccounts = filterStatus switch
        {
            AccountFilter.Active => _accounts.Where(account => !account.ClosedDate.HasValue)
                .ToList(),
            AccountFilter.Closed => _accounts.Where(account => account.ClosedDate.HasValue)
                .ToList(),
            _ => _accounts
        };
    }
}
