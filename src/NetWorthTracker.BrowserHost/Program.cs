using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Hosting.StaticWebAssets;

using NetWorthTracker.Common;
using NetWorthTracker.BrowserHost.Data;
using NetWorthTracker.Business.Features.Accounts.Persistence;
using NetWorthTracker.Business.Features.FinancialSummary.Persistence;
using NetWorthTracker.Business.Features.MonthlyBalances.Persistence;

namespace NetWorthTracker.BrowserHost;

public static class BrowserApplication
{
    public static WebApplication CreateWebApplication(string[] args, TimeProvider? timeProvider = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ApplicationName = typeof(BrowserApplication).Assembly.GetName().Name
        });
        StaticWebAssetsLoader.UseStaticWebAssets(builder.Environment, builder.Configuration);
        LocalEnvFile.AddToConfiguration(builder.Configuration);
        var clock = timeProvider ?? TimeProvider.System;

        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();
        builder.Services.AddSingleton(clock);
        NetWorthTracker.UI.ServiceRegistry.ConfigureServices(builder.Services);

        var localNow = clock.GetLocalNow();
        var currentMonth = new DateOnly(localNow.Year, localNow.Month, 1);
        builder.Services.AddSingleton(new InMemoryFinancialDataStore(currentMonth));
        builder.Services.AddScoped<IAccountRepository, InMemoryAccountRepository>();
        builder.Services.AddScoped<IMonthlyBalanceRepository, InMemoryMonthlyBalanceRepository>();
        builder.Services.AddScoped<IFinancialSummaryRepository, InMemoryFinancialSummaryRepository>();
        NetWorthTracker.Business.ServiceRegistry.ConfigureServices(builder.Services);
        NetWorthTracker.UI.ServiceRegistry.RegisterSyncfusionLicense(builder.Configuration);

        var app = builder.Build();

        app.MapStaticAssets();
        app.UseAntiforgery();
        app.MapRazorComponents<Components.App>()
            .AddInteractiveServerRenderMode()
            .AddAdditionalAssemblies(typeof(NetWorthTracker.UI.Common.Routes).Assembly);

        return app;
    }
}

public static class Program
{
    public static Task Main(string[] args)
    {
        return BrowserApplication.CreateWebApplication(args).RunAsync();
    }
}
