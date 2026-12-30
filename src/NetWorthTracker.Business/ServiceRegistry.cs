using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.Accounts.Internal;
using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.Business.Features.FinancialSummary.Internal;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Internal;

namespace NetWorthTracker.Business;

public static class ServiceRegistry
{
    public static void ConfigureServices(IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IAccountQueryService, AccountQueryService>();
        services.AddScoped<IAccountClosureQueryService, AccountClosureQueryService>();
        services.AddScoped<IAccountPersistenceService, AccountPersistenceService>();
        services.AddScoped<IMonthlyBalanceQueryService, MonthlyBalanceQueryService>();
        services.AddScoped<IMonthlyBalancePersistenceService, MonthlyBalancePersistenceService>();
        services.AddScoped<IFinancialSummaryService, FinancialSummaryService>();
    }
}
