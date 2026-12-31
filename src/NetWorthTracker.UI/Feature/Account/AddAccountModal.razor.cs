using Microsoft.AspNetCore.Components;

using NetWorthTracker.Business.Features.Accounts.Api;

namespace NetWorthTracker.UI.Feature.Account;

public partial class AddAccountModal
{
    private readonly IAccountPersistenceService _accountService;
    private readonly TimeProvider _clock;
    private AccountType _newAccountType;
    private string _newAccountName = string.Empty;
    private DateOnly? _openDate;
    private string? _accountNameError;
    private bool _isSaving;

    public AddAccountModal(IAccountPersistenceService accountService, TimeProvider clock)
    {
        _accountService = accountService;
        _clock = clock;
    }

    [Parameter]
    public bool IsVisible { get; set; }

    [Parameter]
    public EventCallback<bool> IsVisibleChanged { get; set; }

    [Parameter]
    public EventCallback OnAccountSaved { get; set; }

    protected override void OnInitialized()
    {
        _openDate = DateOnly.FromDateTime(
            _clock.GetLocalNow()
                .DateTime);
    }

    private async Task OnVisibleChanged(bool value)
    {
        if (!value)
        {
            ClearAccountNameError();
        }

        IsVisible = value;
        await IsVisibleChanged.InvokeAsync(value);
    }

    private async Task CloseModal()
    {
        await OnVisibleChanged(false);
        ResetForm();
    }

    private async Task SaveAccount()
    {
        if (_isSaving)
        {
            return;
        }

        _isSaving = true;
        ClearAccountNameError();
        var submittedName = _newAccountName;
        try
        {
            if (_openDate != null)
            {
                var result = await _accountService.AddAccountAsync(
                    new AccountCreateDTO(submittedName, _newAccountType, _openDate.Value, null));

                if (result.IsFailure)
                {
                    if (IsVisible && _newAccountName == submittedName)
                    {
                        _accountNameError = result.Error.Message;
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

    private void ResetForm()
    {
        _newAccountName = string.Empty;
        _newAccountType = AccountType.ASSET;
    }
}
