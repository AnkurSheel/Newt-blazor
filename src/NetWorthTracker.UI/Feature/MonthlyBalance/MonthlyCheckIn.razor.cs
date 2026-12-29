using Microsoft.AspNetCore.Components;

using NetWorthTracker.Business.Features.MonthlyBalances.Api;

namespace NetWorthTracker.UI.Feature.MonthlyBalance;

public partial class MonthlyCheckIn
{
    private int _summaryVersion;
    private bool _isBalanceModalOpen;

    private MonthlyCheckinResponseDTO? _selectedAccountForBalance;

    [CascadingParameter]
    public DateOnly SelectedDate { get; set; }

    private IReadOnlyList<MonthlyCheckinResponseDTO> _monthlyBalances = [];

    private void OpenAddBalanceModal(MonthlyCheckinResponseDTO account)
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
        await LoadMonthlyBalancesAsync();
    }

    protected override async Task OnParametersSetAsync()
    {
        await LoadMonthlyBalancesAsync();
    }

    private async Task LoadMonthlyBalancesAsync()
    {
        var month = SelectedDate;
        IReadOnlyList<MonthlyCheckinResponseDTO> monthlyBalances =
            await MonthlyBalanceService.GetMonthlyBalancesForMonthAsync(month);
        if (month == SelectedDate)
        {
            _monthlyBalances = monthlyBalances;
        }
    }
}
