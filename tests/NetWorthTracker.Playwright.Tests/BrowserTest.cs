using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using NetWorthTracker.BrowserHost;

namespace NetWorthTracker.Playwright.Tests;

public abstract class BrowserTest : IAsyncLifetime
{
    private WebApplication? _application;
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private IBrowserContext? _browserContext;

    protected IPage Page { get; private set; } = null!;

    protected string BaseAddress { get; private set; } = string.Empty;

    protected TimeProvider Clock { get; } = TimeProvider.System;

    public async Task InitializeAsync()
    {
        _application = BrowserApplication.CreateWebApplication([], Clock);
        _application.Urls.Add("http://127.0.0.1:0");
        await _application.StartAsync();

        var server = _application.Services.GetRequiredService<IServer>();
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses
                        ?? throw new InvalidOperationException("The browser host did not expose a listening address.");
        BaseAddress = new Uri($"{addresses.Single().TrimEnd('/')}/").AbsoluteUri;

        _playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        _browserContext = await _browser.NewContextAsync();
        Page = await _browserContext.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        if (_browserContext is not null)
        {
            await _browserContext.CloseAsync();
        }

        if (_browser is not null)
        {
            await _browser.CloseAsync();
        }

        _playwright?.Dispose();

        if (_application is not null)
        {
            await _application.StopAsync();
            await _application.DisposeAsync();
        }
    }
}
