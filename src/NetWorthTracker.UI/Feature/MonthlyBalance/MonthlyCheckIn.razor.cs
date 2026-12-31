using Microsoft.AspNetCore.Components;

using NetWorthTracker.Business.Features.MonthlyBalances.Api;

namespace NetWorthTracker.UI.Feature.MonthlyBalance;

public partial class MonthlyCheckIn
{
    private readonly IMonthlyBalanceQueryService _monthlyBalanceService;
    private int _summaryVersion;
    private bool _isBalanceModalOpen;
    private MonthlyCheckinResponseDTO? _selectedAccountForBalance;
    private IReadOnlyList<MonthlyCheckinResponseDTO> _monthlyBalances = [];

    public MonthlyCheckIn(IMonthlyBalanceQueryService monthlyBalanceService)
    {
        _monthlyBalanceService = monthlyBalanceService;
    }

    [CascadingParameter]
    public DateOnly SelectedDate { get; set; }

    private int SelectedAccountId => _selectedAccountForBalance?.AccountId ?? 0;

    private string SelectedAccountName => _selectedAccountForBalance?.Name ?? string.Empty;

    private decimal StartingBalance => _selectedAccountForBalance?.BalanceOnDate ?? 0m;

    private string BalanceActionTitle(MonthlyCheckinResponseDTO account)
    {
        return account.BalanceOnDate.HasValue ? $"Balance already recorded for {SelectedDate:MMM yyyy}" : "Add balance";
    }

    private static string FormatBalance(MonthlyCheckinResponseDTO account)
    {
        return account.BalanceOnDate?.ToString("C2") ?? "No Data";
    }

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
            await _monthlyBalanceService.GetMonthlyBalancesForMonthAsync(month);
        if (month == SelectedDate)
        {
            _monthlyBalances = monthlyBalances;
        }
    }
}
