using AngleSharp.Html.Dom;

using Bunit;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Results;
using NetWorthTracker.UI.Feature.MonthlyBalance;
using NetWorthTracker.UI.Tests.TestHelpers;

namespace NetWorthTracker.UI.Tests.Feature.MonthlyBalance;

public sealed class AddMonthlyBalanceModalTests : BunitContext
{
    private static readonly DateOnly June = new(2026, 6, 1);
    private readonly Mock<IMonthlyBalanceService> _monthlyBalanceService = new();

    public AddMonthlyBalanceModalTests()
    {
        this.ConfigureServices(services => services.AddSingleton(_monthlyBalanceService.Object));
    }

    [Fact]
    public async Task Balance_form_stays_open_with_an_error_when_the_account_is_inactive_for_the_selected_month()
    {
        RejectJuneBalance();
        var saved = false;
        var closed = false;
        IRenderedComponent<AddMonthlyBalanceModal> modal = RenderModal(
            () => saved = true,
            visible => closed = !visible);

        await PressSaveButton(modal);

        Assert.Multiple(
            () => Assert.Single(modal.GetAllByRole("alert", MonthlyBalanceErrors.AccountNotEligible.Message)),
            () => Assert.False(saved),
            () => Assert.False(closed));
    }

    [Fact]
    public async Task Inactive_account_error_clears_when_the_selected_month_changes()
    {
        RejectJuneBalance();
        IRenderedComponent<AddMonthlyBalanceModal> modal = RenderModal();
        await PressSaveButton(modal);

        await PickerInteraction.ChangeMonthAsync(modal, "Transaction Date", June.AddMonths(-1));

        Assert.Empty(modal.GetAllByRole("alert"));
    }

    [Theory]
    [InlineData(345, 345)]
    [InlineData(null, 0)]
    public async Task Copying_the_previous_balance_in_january_uses_the_december_balance_or_zero_if_missing(
        int? decemberBalance,
        double expected
    )
    {
        _monthlyBalanceService.Setup(service => service.GetBalanceByDateAsync(12, new DateOnly(2025, 12, 1)))
            .ReturnsAsync(decemberBalance);
        IRenderedComponent<AddMonthlyBalanceModal> modal = RenderModal();
        await PickerInteraction.ChangeMonthAsync(modal, "Transaction Date", new DateOnly(2026, 1, 1));

        await modal.GetByRole("button", "Copy balance from last month")
            .ClickAsync();

        var amount = Assert.IsAssignableFrom<IHtmlInputElement>(modal.GetByLabelText("Balance Amount"));
        Assert.Equal(expected, amount.ValueAsNumber);
    }

    private void RejectJuneBalance()
    {
        _monthlyBalanceService.Setup(service => service.AddMonthlyBalanceAsync(
                It.Is<MonthlyBalanceCreateDTO>(balance
                    => balance.AccountId == 12 && balance.BalanceDate == June && balance.Amount == 100m)))
            .ReturnsAsync(Result.Failure(MonthlyBalanceErrors.AccountNotEligible));
    }

    [Fact]
    public async Task Balance_is_saved_after_switching_to_a_month_when_the_account_is_active()
    {
        var may = June.AddMonths(-1);
        RejectJuneBalance();
        _monthlyBalanceService.Setup(service => service.AddMonthlyBalanceAsync(
                It.Is<MonthlyBalanceCreateDTO>(balance
                    => balance.AccountId == 12 && balance.BalanceDate == may && balance.Amount == 100m)))
            .ReturnsAsync(Result.Success());
        var saved = false;
        var visibilityChanges = new List<bool>();
        IRenderedComponent<AddMonthlyBalanceModal> modal = RenderModal(() => saved = true, visibilityChanges.Add);
        await PressSaveButton(modal);
        await PickerInteraction.ChangeMonthAsync(modal, "Transaction Date", may);

        await PressSaveButton(modal);

        Assert.Multiple(
            () => Assert.True(saved),
            () => Assert.Equal(new[] { false }, visibilityChanges));
    }

    [Fact]
    public async Task Save_button_is_disabled_while_a_balance_is_being_saved()
    {
        var completion = new TaskCompletionSource<Result>(TaskCreationOptions.RunContinuationsAsynchronously);
        _monthlyBalanceService.Setup(service => service.AddMonthlyBalanceAsync(It.IsAny<MonthlyBalanceCreateDTO>()))
            .Returns(completion.Task);
        IRenderedComponent<AddMonthlyBalanceModal> modal = RenderModal();

        var save = PressSaveButton(modal);

        try
        {
            await modal.WaitForAssertionAsync(() => Assert.True(
                modal.GetByRole("button", "Save Transaction")
                    .HasAttribute("disabled")));
        }
        finally
        {
            completion.SetResult(Result.Success());
            await save;
        }
    }

    private IRenderedComponent<AddMonthlyBalanceModal> RenderModal(
        Action? onSaved = null,
        Action<bool>? onVisibilityChanged = null
    )
    {
        return Render<AddMonthlyBalanceModal>(parameters => parameters.Add(component => component.IsVisible, true)
            .Add(component => component.AccountId, 12)
            .Add(component => component.AccountName, "Savings")
            .Add(component => component.StartingBalance, 100m)
            .Add(
                component => component.IsVisibleChanged,
                onVisibilityChanged
                ?? (_ =>
                {
                }))
            .Add(
                component => component.OnTransactionSaved,
                onSaved
                ?? (() =>
                {
                })));
    }

    private static Task PressSaveButton(IRenderedComponent<AddMonthlyBalanceModal> modal)
    {
        return modal.GetByRole("button", "Save Transaction")
            .ClickAsync(new MouseEventArgs());
    }
}
