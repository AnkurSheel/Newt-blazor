namespace NetWorthTracker.UI.Feature.Settings;

internal static class ThemeCatalog
{
    public const AppTheme Default = AppTheme.WarmPaper;

    public static IReadOnlyList<ThemeOption> Options { get; } =
    [
        new(AppTheme.WarmPaper, "warm-paper", "Warm Paper"),
        new(AppTheme.EmberLedger, "ember-ledger", "Ember Ledger"),
        new(AppTheme.SageLedger, "sage-ledger", "Sage Ledger"),
        new(AppTheme.PineShadow, "pine-shadow", "Pine Shadow")
    ];

    public static AppTheme Resolve(string? themeId)
    {
        return Options.FirstOrDefault(option => option.Id == themeId)
                   ?.Theme
               ?? Default;
    }
}
