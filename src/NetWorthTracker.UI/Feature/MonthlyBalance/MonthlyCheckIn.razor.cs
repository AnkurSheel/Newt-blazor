using Microsoft.AspNetCore.Components;

using NetWorthTracker.Business.Features.Accounts.Api;

namespace NetWorthTracker.UI.Feature.MonthlyBalance;

public partial class MonthlyCheckIn
{
    private IReadOnlyList<AccountResponseDTO> _eligibleAccounts = new List<AccountResponseDTO>();

    private int _summaryVersion;
    private bool _isBalanceModalOpen;

    private AccountResponseDTO? _selectedAccountForBalance;

    [CascadingParameter]
    public DateOnly SelectedDate { get; set; }

    private IEnumerable<AccountResponseDTO> Accounts => _eligibleAccounts;

    private void OpenAddBalanceModal(AccountResponseDTO account)
    {
        if (account.BalanceOnDate.HasValue)
        {
            return;
        }

        _selectedAccountForBalance = account;
        _isBalanceModalOpen = true;
    }

    private async Task Refresh()
    {
        _summaryVersion++;
        await LoadAccountsAsync();
    }

    protected override async Task OnParametersSetAsync()
    {
        await LoadAccountsAsync();
    }

    private async Task LoadAccountsAsync()
    {
        _eligibleAccounts = await AccountService.GetActiveAccountsAsync(SelectedDate);
    }
}
