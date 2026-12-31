namespace NetWorthTracker.Business.Features.Accounts.Api;

public sealed record AccountClosureEligibility
{
    public AccountClosureEligibility(DateOnly OpenMonth, DateOnly? LastBalanceMonth, DateOnly CurrentMonth)
    {
        this.OpenMonth = OpenMonth;
        this.LastBalanceMonth = LastBalanceMonth;
        this.CurrentMonth = CurrentMonth;
    }

    public DateOnly EarliestMonth => (LastBalanceMonth > OpenMonth ? LastBalanceMonth.Value : OpenMonth).AddMonths(1);

    public DateOnly OpenMonth { get; init; }

    public DateOnly? LastBalanceMonth { get; init; }

    public DateOnly CurrentMonth { get; init; }

    public bool Allows(DateOnly month)
    {
        return month >= EarliestMonth && month <= CurrentMonth;
    }

    public void Deconstruct(out DateOnly OpenMonth, out DateOnly? LastBalanceMonth, out DateOnly CurrentMonth)
    {
        OpenMonth = this.OpenMonth;
        LastBalanceMonth = this.LastBalanceMonth;
        CurrentMonth = this.CurrentMonth;
    }
}
