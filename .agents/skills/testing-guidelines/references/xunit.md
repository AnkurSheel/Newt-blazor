# xUnit

## Test names

Read the name on its own. Can someone unfamiliar with the system tell what happens and under what circumstances? Replace vague terms such as `correctly` or `as_expected` with the observable result. Include the detail that makes the case distinct and only claim what the test checks.

- Name the action and outcome, as in `Search_results_update_when_the_filter_changes`.
- Distinguish a missing value from a valid zero, as in `Zero_is_accepted_when_a_count_is_required`.
- State the exact boundary, as in `Registration_closes_at_midnight_on_the_deadline`.
- Keep technical terms when they identify the rule being tested, such as which code a module can access or which records a database query selects.

When renaming a test with a matching Verify snapshot, rename the snapshot file too. Preserve its contents for a naming-only change.

## Test cases and assertions

Use separate `[Fact]` methods for enabled and disabled feature flags. Use `[Theory]` with `[InlineData]` for simple boundary cases. Boolean data is fine when it is itself the input under test and does not select setup or assertions.

Pass each related property check to `Assert.Multiple` as a separate delegate so failures are reported together.

```csharp
Assert.Multiple(
    () => Assert.Equal("required", error.Code),
    () => Assert.Equal("Name is required.", error.Message));
```
