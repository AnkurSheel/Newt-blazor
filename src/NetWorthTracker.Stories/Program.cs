using BlazingStory.Components;
using NetWorthTracker.Stories.Components.Pages;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
NetWorthTracker.UI.ServiceRegistry.ConfigureServices(builder.Services);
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
