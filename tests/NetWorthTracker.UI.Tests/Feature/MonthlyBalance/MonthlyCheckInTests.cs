using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Results;
using NetWorthTracker.TestHelpers;
using NetWorthTracker.UI.Components;
using NetWorthTracker.UI.Feature.MonthlyBalance;
using NetWorthTracker.UI.Tests.TestHelpers;

namespace NetWorthTracker.UI.Tests.Feature.MonthlyBalance;

public sealed class MonthlyCheckInTests : BunitContext
{
    private readonly Mock<IAccountService> _accountService = new();
    private readonly Mock<IMonthlyBalanceService> _monthlyBalanceService = new();
    private readonly DateOnly _selectedDate = new(2026, 6, 1);

    public MonthlyCheckInTests()
    {
        ServiceRegistry.ConfigureServices(Services);
        Services.AddSingleton(_accountService.Object);
        Services.AddSingleton(_monthlyBalanceService.Object);
        ComponentFactories.AddStub<FinancialSummaryContainer>();
        SetRendererInfo(new RendererInfo("WebView", true));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task Active_account_names_are_displayed_on_initial_load()
    {
        AccountTestHelpers.SetupActiveAccountService(
            _accountService,
            new List<AccountResponseDTO>
            {
                AccountTestHelpers.CreateAccountResponseDto(name: "Checking")
            });

        IRenderedComponent<CascadingValue<DateOnly>> cut = RenderCheckIn(_selectedDate);

        await cut.WaitForAssertionAsync(() => Assert.Contains("Checking", cut.Markup));
    }

    [Fact]
    public async Task Balance_is_formatted_and_add_action_disabled_when_balance_exists()
    {
        AccountTestHelpers.SetupActiveAccountService(
            _accountService,
            new List<AccountResponseDTO>
            {
                AccountTestHelpers.CreateAccountResponseDto(name: "Checking", balanceOnDate: 1234.5m)
            });

        IRenderedComponent<CascadingValue<DateOnly>> cut = RenderCheckIn(_selectedDate);

        await cut.WaitForAssertionAsync(() =>
        {
            Assert.Multiple(
                () => Assert.Contains(1234.5m.ToString("C2"), cut.Markup),
                () => Assert.True(
                    cut.GetByRole("button", "+ Txn")
                        .HasAttribute("disabled")));
        });
    }

    [Fact]
    public async Task Add_action_opens_modal_when_balance_is_missing()
    {
        AccountTestHelpers.SetupActiveAccountService(
            _accountService,
            new List<AccountResponseDTO>
            {
                AccountTestHelpers.CreateAccountResponseDto(name: "Checking")
            });

        IRenderedComponent<CascadingValue<DateOnly>> cut = RenderCheckIn(_selectedDate);

        await cut.GetByRole("button", "+ Txn").ClickAsync();

        await cut.WaitForAssertionAsync(() => Assert.Contains("Save Transaction", cut.Markup));
    }

    [Fact]
    public async Task Add_action_is_enabled_when_balance_is_missing()
    {
        AccountTestHelpers.SetupActiveAccountService(
            _accountService,
            new List<AccountResponseDTO>
            {
                AccountTestHelpers.CreateAccountResponseDto(name: "Checking")
            });

        IRenderedComponent<CascadingValue<DateOnly>> cut = RenderCheckIn(_selectedDate);

        await cut.WaitForAssertionAsync(() => Assert.False(
            cut.GetByRole("button", "+ Txn")
                .HasAttribute("disabled")));
    }

    [Fact]
    public async Task Zero_balance_is_displayed_and_add_action_disabled()
    {
        AccountTestHelpers.SetupActiveAccountService(
            _accountService,
            new List<AccountResponseDTO>
            {
                AccountTestHelpers.CreateAccountResponseDto(name: "Checking", balanceOnDate: 0m)
            });

        IRenderedComponent<CascadingValue<DateOnly>> cut = RenderCheckIn(_selectedDate);

        await cut.WaitForAssertionAsync(() =>
        {
            Assert.Multiple(
                () => Assert.Contains(0m.ToString("C2"), cut.Markup),
                () => Assert.True(
                    cut.GetByRole("button", "+ Txn")
                        .HasAttribute("disabled")));
        });
    }

    [Fact]
    public async Task Empty_state_and_accounts_link_are_shown_when_no_active_accounts_exist()
    {
        AccountTestHelpers.SetupActiveAccountService(_accountService, new List<AccountResponseDTO>());

        IRenderedComponent<CascadingValue<DateOnly>> cut = RenderCheckIn(_selectedDate);

        await cut.WaitForAssertionAsync(() =>
        {
            Assert.Multiple(
                () => Assert.Contains("There are no active accounts", cut.Markup),
                () => Assert.Contains("href=\"/accounts\"", cut.Markup),
                () => Assert.Empty(cut.FindAll("table")));
        });
    }

    [Fact]
    public async Task Account_grid_is_not_reloaded_after_a_monthly_balance_is_saved()
    {
        var saved = false;
        _accountService.Setup(service => service.GetActiveAccountsAsync(_selectedDate))
            .ReturnsAsync(() => new List<AccountResponseDTO>
            {
                AccountTestHelpers.CreateAccountResponseDto(name: "Checking", balanceOnDate: saved ? 1234m : null)
            });
        _monthlyBalanceService.Setup(service => service.AddMonthlyBalanceAsync(It.IsAny<MonthlyBalanceCreateDTO>()))
            .Callback(() => saved = true)
            .ReturnsAsync(Result.Success());
        var cut = RenderCheckIn(_selectedDate);
        await cut.GetByRole("button", "+ Txn").ClickAsync();

        await cut.GetByRole("button", "Save Transaction").ClickAsync();

        Assert.Multiple(
            () => Assert.Contains("No Data", cut.Markup),
            () => Assert.False(cut.GetByRole("button", "+ Txn").HasAttribute("disabled")));
    }

    private IRenderedComponent<CascadingValue<DateOnly>> RenderCheckIn(DateOnly selectedDate)
    {
        return Render<CascadingValue<DateOnly>>(parameters => parameters.Add(component => component.Value, selectedDate)
            .AddChildContent<MonthlyCheckIn>());
    }
}
