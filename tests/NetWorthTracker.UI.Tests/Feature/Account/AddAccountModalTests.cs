using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Results;
using NetWorthTracker.UI.Feature.Account;
using NetWorthTracker.UI.Tests.TestHelpers;

namespace NetWorthTracker.UI.Tests.Feature.Account;

public sealed class AddAccountModalTests : BunitContext
{
    private readonly Mock<IAccountService> _accountServiceMock = new();

    public AddAccountModalTests()
    {
        this.ConfigureServices(services =>
        {
            services.AddSingleton(_accountServiceMock.Object);
        });
    }

    [Fact]
    public async Task Date_error_is_shown_when_an_account_closes_in_its_opening_month()
    {
        var month = new DateOnly(2026, 4, 1);
        _accountServiceMock.Setup(service => service.AddAccountAsync(It.IsAny<AccountCreateDTO>()))
            .ReturnsAsync(Result.Success());
        _accountServiceMock.Setup(service => service.AddAccountAsync(
                It.Is<AccountCreateDTO>(account
                    => account.Name == "Checking" && account.OpenDate == month && account.ClosedDate == month)))
            .ReturnsAsync(Result.Failure(AccountErrors.InvalidDates));
        IRenderedComponent<AddAccountModal> modal = RenderModal();
        await EnterAccountNameAsync(modal, "Checking");
        await PickerInteraction.ChangeMonthAsync(modal, "Open Date", month);
        await modal.GetByRole("checkbox")
            .ChangeAsync(new ChangeEventArgs { Value = true });
        await PickerInteraction.ChangeMonthAsync(modal, "Closed Date", month);

        await PressSaveButton(modal);

        Assert.Single(modal.GetAllByRole("alert", AccountErrors.InvalidDates.Message));
    }

    [Fact]
    public async Task Account_dialog_stays_open_with_an_error_when_the_name_is_blank()
    {
        SetupAccountServiceError(string.Empty, AccountErrors.InvalidName);

        var saved = false;
        var closed = false;
        IRenderedComponent<AddAccountModal> modal = RenderModal(() => saved = true, visible => closed = !visible);

        await PressSaveButton(modal);

        var error = modal.GetByText(AccountErrors.InvalidName.Message);
        Assert.Multiple(
            () => Assert.Equal("alert", error.GetAttribute("role")),
            () => Assert.False(saved),
            () => Assert.False(closed));
    }

    [Fact]
    public async Task Duplicate_name_error_keeps_the_account_dialog_open()
    {
        SetupAccountServiceError("Checking", AccountErrors.DuplicateName);
        var saved = false;
        var closed = false;
        IRenderedComponent<AddAccountModal> modal = RenderModal(() => saved = true, visible => closed = !visible);
        await EnterAccountNameAsync(modal, "Checking");

        await PressSaveButton(modal);

        Assert.Multiple(
            () => Assert.Single(modal.GetAllByRole("alert", AccountErrors.DuplicateName.Message)),
            () => Assert.False(saved),
            () => Assert.False(closed));
    }

    [Fact]
    public async Task Account_is_saved_after_duplicate_name_is_corrected()
    {
        SetupAccountServiceError("Checking", AccountErrors.DuplicateName);
        var openMonth = new DateOnly(2026, 4, 1);
        _accountServiceMock.Setup(service => service.AddAccountAsync(
                It.Is<AccountCreateDTO>(account
                    => account.Name == "Savings"
                       && account.Type == AccountType.ASSET
                       && account.OpenDate == openMonth
                       && account.ClosedDate == null)))
            .ReturnsAsync(Result.Success());
        var saved = false;
        var closed = false;
        IRenderedComponent<AddAccountModal> modal = RenderModal(() => saved = true, visible => closed = !visible);
        await EnterAccountNameAsync(modal, "Checking");
        await PickerInteraction.ChangeMonthAsync(modal, "Open Date", openMonth);
        await PressSaveButton(modal);
        await EnterAccountNameAsync(modal, "Savings");

        await PressSaveButton(modal);

        Assert.Multiple(
            () => Assert.True(saved),
            () => Assert.True(closed));
    }

    [Fact]
    public async Task Opening_date_defaults_to_the_current_local_month()
    {
        _accountServiceMock.Setup(service => service.AddAccountAsync(It.IsAny<AccountCreateDTO>()))
            .ReturnsAsync(Result.Success());
        IRenderedComponent<AddAccountModal> modal = RenderModal();
        await EnterAccountNameAsync(modal, "Savings");

        await PressSaveButton(modal);

        _accountServiceMock.Verify(
            service => service.AddAccountAsync(
                It.Is<AccountCreateDTO>(account => account.OpenDate.Year == 2026 && account.OpenDate.Month == 6)),
            Times.Once);
    }

    [Fact]
    public async Task Save_button_is_disabled_while_an_account_is_being_saved()
    {
        // Arrange
        var completion = new TaskCompletionSource<Result>(TaskCreationOptions.RunContinuationsAsynchronously);
        _accountServiceMock.Setup(s => s.AddAccountAsync(It.IsAny<AccountCreateDTO>()))
            .Returns(completion.Task);

        IRenderedComponent<AddAccountModal> modal = RenderModal();
        await EnterAccountNameAsync(modal, "Savings");

        var save = PressSaveButton(modal);

        try
        {
            await modal.WaitForAssertionAsync(() => Assert.True(
                modal.GetByRole("button", "Save Account")
                    .HasAttribute("disabled")));
        }
        finally
        {
            completion.SetResult(Result.Success());
            await save;
        }
    }

    private static Task EnterAccountNameAsync(IRenderedComponent<AddAccountModal> modal, object? accountName)
    {
        return modal.GetByLabelText("Account Name")
            .ChangeAsync(new ChangeEventArgs { Value = accountName });
    }

    private IRenderedComponent<AddAccountModal> RenderModal(
        Action? onSaved = null,
        Action<bool>? onVisibilityChanged = null
    )
    {
        return Render<AddAccountModal>(parameters => parameters.Add(component => component.IsVisible, true)
            .Add(
                component => component.OnAccountSaved,
                onSaved
                ?? (() =>
                {
                }))
            .Add(
                component => component.IsVisibleChanged,
                onVisibilityChanged
                ?? (_ =>
                {
                })));
    }

    private void SetupAccountServiceError(string accountName, Error error)
    {
        _accountServiceMock.Setup(s => s.AddAccountAsync(It.Is<AccountCreateDTO>(dto => dto.Name == accountName)))
            .ReturnsAsync(Result.Failure(error));
    }

    private static Task PressSaveButton(IRenderedComponent<AddAccountModal> modal)
    {
        var save = modal.GetByRole("button", "Save Account")
            .ClickAsync(new MouseEventArgs());

        return save;
    }
}
