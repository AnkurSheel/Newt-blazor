using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

using NetWorthTracker.Business.Features.Accounts.Api;

namespace NetWorthTracker.UI.Feature.Account;

public partial class CloseAccountModal
{
    private readonly IAccountClosureQueryService _closureQueries;
    private readonly IAccountPersistenceService _accounts;
    private readonly ILogger<CloseAccountModal> _logger;
    private AccountClosureEligibility? _eligibility;
    private DateOnly? _month;
    private string? _error;
    private bool _loading = true;
    private bool _saving;
    private string? _blockedReason;
    private string? _availableFrom;

    public CloseAccountModal(
        IAccountClosureQueryService closureQueries,
        IAccountPersistenceService accounts,
        ILogger<CloseAccountModal> logger
    )
    {
        _closureQueries = closureQueries;
        _accounts = accounts;
        _logger = logger;
    }

    [Parameter]
    [EditorRequired]
    public AccountResponseDTO Account { get; set; } = null!;

    [Parameter]
    public EventCallback OnCancel { get; set; }

    [Parameter]
    public EventCallback OnClosed { get; set; }

    private string OpenedMonth => Account.OpenDate.ToString("MMM yyyy");

    private bool SaveDisabled => _saving || !ValidMonth;

    private bool CanChoose => _eligibility != null && _eligibility.Allows(_eligibility.CurrentMonth);

    private bool ValidMonth => _month.HasValue && _eligibility?.Allows(_month.Value) == true;

    private string DismissLabel => CanChoose ? "Cancel" : "OK";

    private DateTime MinimumDate => _eligibility!.EarliestMonth.ToDateTime(TimeOnly.MinValue);

    private DateTime MaximumDate => _eligibility!.CurrentMonth.ToDateTime(TimeOnly.MinValue);

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _eligibility = await _closureQueries.GetAccountClosureEligibilityAsync(Account.Id);
            _month = _eligibility?.CurrentMonth;
            if (_eligibility == null)
            {
                _error = AccountErrors.ClosureUnavailable.Message;
            }
            else if (!CanChoose)
            {
                _blockedReason = _eligibility.LastBalanceMonth >= _eligibility.OpenMonth
                    ? $"A balance has already been recorded for {_eligibility.LastBalanceMonth:MMMM yyyy}."
                    : $"The opening month is {_eligibility.OpenMonth:MMMM yyyy}.";
                _availableFrom = $"You can close this account from {_eligibility.EarliestMonth:MMMM yyyy}.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to check account closure");
            _error = "Could not check balances. Please try again.";
        }
        finally
        {
            _loading = false;
        }
    }

    private Task VisibilityChanged(bool visible)
    {
        return visible || _saving ? Task.CompletedTask : OnCancel.InvokeAsync();
    }

    private void ChangeMonth(DateOnly? value)
    {
        _month = value.HasValue ? new DateOnly(value.Value.Year, value.Value.Month, 1) : null;
        _error = ValidMonth ? null : "Select an available closing month.";
    }

    private async Task SaveAsync()
    {
        if (SaveDisabled || _month == null)
        {
            return;
        }

        _saving = true;
        try
        {
            var result = await _accounts.CloseAccountAsync(Account.Id, _month.Value);
            if (result.IsFailure)
            {
                _error = result.Error.Message;

                return;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to close account");
            _error = "Could not close the account. Please try again.";

            return;
        }
        finally
        {
            _saving = false;
        }

        await OnClosed.InvokeAsync();
    }
}
