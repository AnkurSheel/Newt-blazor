using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using NetWorthTracker.TestHelpers;

namespace NetWorthTracker.UI.Tests.TestHelpers;

internal static class UiTestServices
{
    public static void ConfigureServices(this BunitContext context, Action<IServiceCollection> mockServices)
    {
        var clock = new FixedClock(
            new DateTimeOffset(
                2026,
                6,
                15,
                0,
                0,
                0,
                TimeSpan.Zero));

        ServiceRegistry.ConfigureServices(context.Services);

        context.Services.AddSingleton<TimeProvider>(clock);

        mockServices(context.Services);

        context.SetRendererInfo(new RendererInfo("WebView", true));
        context.JSInterop.Mode = JSRuntimeMode.Loose;
    }
}
