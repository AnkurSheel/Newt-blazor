# NetWorthTracker test conventions

Check `tests/NetWorthTracker.TestHelpers` for shared account helpers.

## Blazor

In `tests/NetWorthTracker.UI.Tests`, import `NetWorthTracker.UI.Tests.TestHelpers` for the role queries in `BunitExtensions.cs`. Use `GetByRole` for one match and `GetAllByRole` for a collection.

```csharp
var save = cut.GetByRole("button", "Save");
Assert.True(save.HasAttribute("disabled"));
```

## Persistence

Use a fresh `SqliteTestDatabase` from `tests/NetWorthTracker.Data.Tests/TestHelpers` per test. It creates the schema and keeps the in-memory SQLite database alive across contexts. Pass it to the repository as the context factory and dispose it after the test.

Use the local `AccountTestHelpers` and `MonthlyBalanceTestHelpers` for setup. Obtain a fresh verification context with `CreateDbContextAsync()`.

For SQL snapshots, call `ClearCapturedSql()` after setup and inspect `LastExecutedSql` or `ExecutedCommands` before any verification query.
