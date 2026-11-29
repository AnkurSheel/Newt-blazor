using BlazingStory.Components;
using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Stories.Components.Pages;
using NetWorthTracker.Stories.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
NetWorthTracker.UI.ServiceRegistry.ConfigureServices(builder.Services);
builder.Services.AddSingleton<TimeProvider, StoryTimeProvider>();
builder.Services.AddScoped<AccountStoryService>();
builder.Services.AddScoped<IAccountService>(services => services.GetRequiredService<AccountStoryService>());
builder.Services.AddScoped<IFinancialSummaryService, FinancialSummaryStoryService>();
builder.Services.AddScoped<IMonthlyBalanceService, MonthlyBalanceStoryService>();
NetWorthTracker.UI.ServiceRegistry.RegisterSyncfusionLicense(builder.Configuration);

var app = builder.Build();

app.MapStaticAssets();
app.UseRouting();
app.UseAntiforgery();

app.MapGet("/app-host.css", () => Results.File(
    Path.Combine(app.Environment.ContentRootPath, "..", "NetWorthTracker.App", "wwwroot", "css", "app.css"),
    "text/css"));

app.MapRazorComponents<BlazingStoryServerComponent<IndexPage, IFramePage>>()
    .AddInteractiveServerRenderMode();

app.Run();
