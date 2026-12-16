namespace NetWorthTracker.Business.Features.FinancialSummary.Api;

public record MonthlySummaryDTO(DateOnly SelectedDate, decimal TotalAssets, decimal TotalLiabilities)
{
    public decimal NetWorth => TotalAssets - TotalLiabilities;
}
