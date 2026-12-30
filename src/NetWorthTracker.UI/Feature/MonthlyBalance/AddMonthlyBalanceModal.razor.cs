using Microsoft.AspNetCore.Components;

using NetWorthTracker.Business.Features.MonthlyBalances.Api;

namespace NetWorthTracker.UI.Feature.MonthlyBalance;

public partial class AddMonthlyBalanceModal
{
    private readonly IMonthlyBalanceQueryService _balanceQueries;
    private readonly IMonthlyBalancePersistenceService _monthlyBalanceService;
    private decimal _balance;
    private string? _errorMessage;
    private bool _isSaving;

    public AddMonthlyBalanceModal(
        IMonthlyBalanceQueryService balanceQueries,
        IMonthlyBalancePersistenceService monthlyBalanceService
    )
    {
        _balanceQueries = balanceQueries;
        _monthlyBalanceService = monthlyBalanceService;
    }

    [Parameter]
    public bool IsVisible { get; set; }

    [Parameter]
    public EventCallback<bool> IsVisibleChanged { get; set; }

    [Parameter]
    public required DateOnly BalanceMonth { get; set; }

    [Parameter]
    public required int AccountId { get; set; }

    [Parameter]
    public required string AccountName { get; set; }

    [Parameter]
    public decimal StartingBalance { get; set; }

    [Parameter]
    public EventCallback OnBalanceSaved { get; set; }

    private string BalanceMonthLabel => BalanceMonth.ToString("MMMM yyyy");

    protected override void OnParametersSet()
    {
        _balance = StartingBalance;
    }

    private async Task CopyBalanceFromLastMonthAsync()
    {
        var lastMonthDate = BalanceMonth.AddMonths(-1);
        var lastMonthBalance = await _balanceQueries.GetBalanceForMonthAsync(AccountId, lastMonthDate);
        _balance = lastMonthBalance ?? 0.0m;
    }

    private async Task SaveMonthlyBalance()
    {
        if (_isSaving)
        {
            return;
        }

        _isSaving = true;
        _errorMessage = null;
        try
        {
            var result = await _monthlyBalanceService.AddMonthlyBalanceAsync(
                new MonthlyBalanceCreateDTO(AccountId, BalanceMonth, _balance));
            if (result.IsFailure)
            {
                _errorMessage = result.Error.Message;
                return;
            }

            await OnBalanceSaved.InvokeAsync();
            await CloseModal();
        }
        finally
        {
            _isSaving = false;
        }
    }

    private Task OnVisibleChanged(bool isVisible)
    {
        return !isVisible && IsVisible ? CloseModal() : Task.CompletedTask;
    }

    private async Task CloseModal()
    {
        _errorMessage = null;
        IsVisible = false;
        await IsVisibleChanged.InvokeAsync(false);
    }
}
