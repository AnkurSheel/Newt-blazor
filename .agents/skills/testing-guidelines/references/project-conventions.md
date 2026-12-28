# NetWorthTracker test conventions

## Test names and placement

Capitalize only the first word and separate words with underscores. Apply the [shared naming guidance](xunit.md#test-names) with these conventions.

- Distinguish a missing balance from a recorded zero. For example, `Adding_another_balance_is_disabled_even_when_the_recorded_balance_is_zero` explains why zero matters.
- Use `balance` for the monthly amount an account holds or owes. Reserve `transaction` for an individual movement of money or a literal UI label.
- Use familiar terms such as asset, liability and net worth. Use debt when it conveys the same meaning, as in `A_decrease_in_debt_counts_as_a_positive_change`.
- Describe missing data and date boundaries directly. For example, `No_balance_is_found_for_the_selected_month_when_only_last_month_has_a_balance` explains what a null result means.

A month change that refreshes balances belongs in `MonthlyCheckInTests`. Preserving that month across pages belongs in `CheckInNavigationTests`. Keep repository tests under the feature that owns the query.

## Coverage and verification

| Layer         | Preferred coverage                                                                             |
|---------------|------------------------------------------------------------------------------------------------|
| Business      | Unit tests for calculations, validation, eligibility and error handling                        |
| Data          | Real SQLite integration tests for constraints, filtering, ordering and persistence             |
| UI algorithms | Focused unit tests for complex transformations such as chart gap handling                      |
| UI journeys   | Page-level bUnit interactions with real child components and mocked service boundaries         |
| Startup       | Fresh and upgraded databases, production service registration and persistence across reopening |
| MAUI host     | Minimal device or desktop smoke checks for launch, WebView and platform integration            |

Cover account eligibility boundaries in the business layer. In the UI, exercise correction and retry after the service rejects an ineligible account. Repeating the entire eligibility matrix through the UI adds little value.

Run the CI selection with `dotnet test NetWorthTracker.Tests.slnf --configuration Release --verbosity normal` using the .NET 10 SDK. It excludes the MAUI host. Follow the [Windows release smoke checklist](../../../../docs/guidelines/windows-release-smoke.md) for platform checks and report them separately.

## Shared helpers

Check `tests/NetWorthTracker.TestHelpers` for shared account helpers.

## Blazor

Use the test-only `this.ConfigureServices` extension before rendering. It calls the production registry first, installs a controlled clock and then applies test overrides so the last registration wins for single-service resolution. Keep the callback limited to registrations. Override the clock only for scenarios that require another time or time zone.

```csharp
var accounts = new Mock<IAccountService>();
accounts.Setup(service => service.GetActiveAccountsAsync(month))
    .ReturnsAsync([account]);

this.ConfigureServices(services =>
{
    services.AddSingleton(accounts.Object);
    services.AddSingleton(Mock.Of<IMonthlyBalanceService>());
});
```

In `tests/NetWorthTracker.UI.Tests`, import `NetWorthTracker.UI.Tests.TestHelpers` for the role queries in `BunitExtensions.cs`. Use `GetByRole` for one match and `GetAllByRole` for a collection.

```csharp
var save = cut.GetByRole("button", "Save");
Assert.True(save.HasAttribute("disabled"));
```

## Persistence

For repository tests, use a fresh `SqliteTestDatabase` from `tests/NetWorthTracker.Data.Tests/TestHelpers` per test. It creates the schema and keeps the in-memory SQLite database alive across contexts. Pass it to the repository as the context factory and dispose it after the test.

Use the local `AccountTestHelpers` and `MonthlyBalanceTestHelpers` for setup. Obtain a fresh verification context with `CreateDbContextAsync()`.

For SQL snapshots, call `ClearCapturedSql()` after setup and inspect `LastExecutedSql` or `ExecutedCommands` before any verification query.

Verify automatically approves new and changed SQL snapshots. Review every snapshot diff before committing. For failure verification, preserve the original baseline in an isolated copy and confirm the deliberate query defect produces the expected mismatch. Inspect the SQL diff and restore the baseline before rerunning. A passing rerun against an automatically replaced baseline proves nothing about regression detection.
