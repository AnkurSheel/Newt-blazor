using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Results;
using NetWorthTracker.TestHelpers;
using NetWorthTracker.UI.Components;
using NetWorthTracker.UI.Feature.MonthlyBalance;
using NetWorthTracker.UI.Tests.TestHelpers;

namespace NetWorthTracker.UI.Tests.Integration;

public sealed class MonthlyCheckInSummaryTests : BunitContext
{
    private readonly Mock<IAccountService> _accountService = new();
    private readonly Mock<IFinancialSummaryService> _financialSummaryService = new();
    private readonly Mock<IMonthlyBalanceService> _monthlyBalanceService = new();
    private readonly DateOnly _selectedDate = new(2026, 6, 1);

    public MonthlyCheckInSummaryTests()
    {
        ServiceRegistry.ConfigureServices(Services);
        Services.AddSingleton(_accountService.Object);
        Services.AddSingleton(_monthlyBalanceService.Object);
        Services.AddSingleton(_financialSummaryService.Object);
        SetRendererInfo(new RendererInfo("WebView", true));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task Summary_and_comparison_refresh_after_a_monthly_balance_is_saved()
    {
        var saved = false;
        AccountTestHelpers.SetupActiveAccountService(
            _accountService,
            new List<AccountResponseDTO> { AccountTestHelpers.CreateAccountResponseDto(name: "Checking") });
        _monthlyBalanceService.Setup(service => service.AddMonthlyBalanceAsync(It.IsAny<MonthlyBalanceCreateDTO>()))
            .Callback(() => saved = true)
            .ReturnsAsync(Result.Success());
        _financialSummaryService.Setup(service => service.GetMonthlySummary(_selectedDate))
            .ReturnsAsync(() => new MonthlySummaryDTO(_selectedDate, saved ? 1234m : 0m, 0m));
        _financialSummaryService.Setup(service => service.GetMonthlyNetworthChangeAsync(_selectedDate))
            .ReturnsAsync(() => new MonthlyNetworthChangeDTO(_selectedDate, saved ? 100m : 0m, null, null, null, null, null));
        _financialSummaryService.Setup(service => service.GetChangeDirection(SummaryType.ASSET, It.IsAny<MonthlyNetworthChangeDTO>()))
            .Returns(ChangeDirection.Positive);
        var cut = RenderCheckIn();
        await cut.GetByRole("button", "+ Txn").ClickAsync();
        await cut.InvokeAsync(() => cut.FindComponent<AddMonthlyBalanceModal>()
            .FindComponent<MonthYearPicker>().Instance.ValueChanged.InvokeAsync(new DateOnly(2000, 1, 1)));

        await cut.GetByRole("button", "Save Transaction").ClickAsync();

        await cut.WaitForAssertionAsync(() =>
        {
            var asset = cut.FindComponents<FinancialCardSummary>()
                .Single(component => component.Instance.SummaryType == SummaryType.ASSET);
            Assert.Multiple(
                () => Assert.Equal(1234m, asset.Instance.Amount),
                () => Assert.Equal(100m, asset.Instance.AbsoluteChange));
        });
    }

    [Fact]
    public async Task Summary_is_not_refreshed_when_a_monthly_balance_entry_is_cancelled()
    {
        var summaryChanged = false;
        AccountTestHelpers.SetupActiveAccountService(
            _accountService,
            new List<AccountResponseDTO> { AccountTestHelpers.CreateAccountResponseDto(name: "Checking") });
        _financialSummaryService.Setup(service => service.GetMonthlySummary(_selectedDate))
            .ReturnsAsync(() => new MonthlySummaryDTO(_selectedDate, summaryChanged ? 1234m : 0m, 0m));
        _financialSummaryService.Setup(service => service.GetMonthlyNetworthChangeAsync(_selectedDate))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        var cut = RenderCheckIn();
        await cut.GetByRole("button", "+ Txn").ClickAsync();
        summaryChanged = true;

        await cut.GetByRole("button", "Cancel").ClickAsync();

        var asset = cut.FindComponents<FinancialCardSummary>()
            .Single(component => component.Instance.SummaryType == SummaryType.ASSET);
        Assert.Equal(0m, asset.Instance.Amount);
    }

    [Fact]
    public async Task Summary_is_not_refreshed_when_a_monthly_balance_save_fails()
    {
        var attempted = false;
        AccountTestHelpers.SetupActiveAccountService(
            _accountService,
            new List<AccountResponseDTO> { AccountTestHelpers.CreateAccountResponseDto(name: "Checking") });
        _monthlyBalanceService.Setup(service => service.AddMonthlyBalanceAsync(It.IsAny<MonthlyBalanceCreateDTO>()))
            .Callback(() => attempted = true)
            .ReturnsAsync(Result.Failure(MonthlyBalanceErrors.AccountNotEligible));
        _financialSummaryService.Setup(service => service.GetMonthlySummary(_selectedDate))
            .ReturnsAsync(() => new MonthlySummaryDTO(_selectedDate, attempted ? 1234m : 0m, 0m));
        _financialSummaryService.Setup(service => service.GetMonthlyNetworthChangeAsync(_selectedDate))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        var cut = RenderCheckIn();
        await cut.GetByRole("button", "+ Txn").ClickAsync();

        await cut.GetByRole("button", "Save Transaction").ClickAsync();

        var asset = cut.FindComponents<FinancialCardSummary>()
            .Single(component => component.Instance.SummaryType == SummaryType.ASSET);
        Assert.Multiple(
            () => Assert.Equal(0m, asset.Instance.Amount),
            () => Assert.Equal(
                MonthlyBalanceErrors.AccountNotEligible.Message,
                cut.FindComponent<AddMonthlyBalanceModal>().GetByRole("alert").TextContent));
    }

    [Fact]
    public async Task Successful_save_closes_the_modal_when_summary_refresh_fails()
    {
        var saved = false;
        AccountTestHelpers.SetupActiveAccountService(
            _accountService,
            new List<AccountResponseDTO> { AccountTestHelpers.CreateAccountResponseDto(name: "Checking") });
        _monthlyBalanceService.Setup(service => service.AddMonthlyBalanceAsync(It.IsAny<MonthlyBalanceCreateDTO>()))
            .Callback(() => saved = true)
            .ReturnsAsync(Result.Success());
        _financialSummaryService.Setup(service => service.GetMonthlySummary(_selectedDate))
            .Returns(() => saved
                ? Task.FromException<MonthlySummaryDTO?>(new InvalidOperationException("Summary unavailable"))
                : Task.FromResult<MonthlySummaryDTO?>(new MonthlySummaryDTO(_selectedDate, 0m, 0m)));
        _financialSummaryService.Setup(service => service.GetMonthlyNetworthChangeAsync(_selectedDate))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        var cut = RenderCheckIn();
        await cut.GetByRole("button", "+ Txn").ClickAsync();

        await cut.GetByRole("button", "Save Transaction").ClickAsync();

        await cut.WaitForAssertionAsync(() => Assert.Multiple(
            () => Assert.True(saved),
            () => Assert.DoesNotContain("Save Transaction", cut.Markup),
            () => Assert.Contains("Summary unavailable", cut.Markup)));
    }

    private IRenderedComponent<CascadingValue<DateOnly>> RenderCheckIn()
    {
        return Render<CascadingValue<DateOnly>>(parameters => parameters.Add(component => component.Value, _selectedDate)
            .AddChildContent<MonthlyCheckIn>());
    }
}
