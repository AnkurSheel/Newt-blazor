using Microsoft.AspNetCore.Components;

using NetWorthTracker.Business.Features.FinancialSummary.Api;
using BusinessSummaryType = NetWorthTracker.Business.Features.FinancialSummary.Api.SummaryType;

namespace NetWorthTracker.Stories.Components;

public partial class FinancialCardSummaryStoryHost : ComponentBase
{
    [Parameter]
    public SummaryType SummaryType { get; set; }

    [Parameter]
    public decimal Amount { get; set; }

    [Parameter]
    public float? PercentageChange { get; set; }

    [Parameter]
    public decimal? AbsoluteChange { get; set; }

    [Parameter]
    public ChangeDirection Direction { get; set; }

    private BusinessSummaryType GetBusinessSummaryType()
    {
        return SummaryType switch
        {
            SummaryType.ASSET => BusinessSummaryType.ASSET,
            SummaryType.LIABILITY => BusinessSummaryType.LIABILITY,
            SummaryType.NETWORTH => BusinessSummaryType.NETWORTH,
            _ => throw new ArgumentOutOfRangeException(nameof(SummaryType), SummaryType, null)
        };
    }
}
