using Microsoft.AspNetCore.Components;

using NetWorthTracker.Business.Features.Accounts.Api;

namespace NetWorthTracker.UI.Feature.Account;

public partial class AddAccountModal
{
    [Parameter]
    public bool IsVisible { get; set; }

    [Parameter]
    public EventCallback<bool> IsVisibleChanged { get; set; }

    [Parameter]
    public EventCallback OnAccountSaved { get; set; }


    private AccountType _newAccountType;
    private string _newAccountName = string.Empty;
    private bool _isAccountClosed;
    private DateOnly? _closedDate;
    private DateOnly? _openDate;
    private string? _accountNameError;
    private string? _accountDateError;
    private bool _isSaving;

    [Inject]
    private TimeProvider Clock { get; set; } = null!;

    protected override void OnInitialized()
    {
        _openDate = DateOnly.FromDateTime(
            Clock.GetLocalNow()
                .DateTime);
    }

    private async Task OnVisibleChanged(bool value)
    {
        if (!value)
        {
            ClearAccountNameError();
            ClearAccountDateError();
        }

        IsVisible = value;
        await IsVisibleChanged.InvokeAsync(value);
    }

    private async Task CloseModal()
    {
        await OnVisibleChanged(false);
        ResetForm();
    }

    private void ToggleClosedState(ChangeEventArgs e)
    {
        ClearAccountDateError();
        _isAccountClosed = (bool)(e.Value ?? false);
        if (!_isAccountClosed)
        {
            _closedDate = null;
        }
    }

    private async Task SaveAccount()
    {
        if (_isSaving)
        {
            return;
        }

        _isSaving = true;
        ClearAccountNameError();
        ClearAccountDateError();
        var submittedName = _newAccountName;
        try
        {
            if (_openDate is not null)
            {
                var result = await AccountService.AddAccountAsync(
                    new AccountCreateDTO(submittedName, _newAccountType, _openDate.Value, _closedDate));

                if (result.IsFailure)
                {
                    if (IsVisible && _newAccountName == submittedName)
                    {
                        if (result.Error == AccountErrors.InvalidDates)
                        {
                            _accountDateError = result.Error.Message;
                        }
                        else
                        {
                            _accountNameError = result.Error.Message;
                        }
                    }

                    return;
                }
            }

            await OnAccountSaved.InvokeAsync();
            await CloseModal();
        }
        finally
        {
            _isSaving = false;
        }
    }

    private void ClearAccountNameError()
    {
        _accountNameError = null;
    }

    private void ClearAccountDateError()
    {
        _accountDateError = null;
    }

    private void ResetForm()
    {
        _newAccountName = string.Empty;
        _newAccountType = AccountType.ASSET;
        _isAccountClosed = false;
        _closedDate = null;
    }
}
