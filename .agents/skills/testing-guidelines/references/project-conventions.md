# NetWorthTracker test conventions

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
