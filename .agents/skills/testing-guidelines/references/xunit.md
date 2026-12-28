# xUnit

Read the test name on its own. A developer should be able to identify the business outcome and scenario without opening the method. Replace vague terms like `correctly` or `as_expected` with the observable result.

- `Net_worth_change_is_unavailable_when_the_previous_month_has_no_summary`
- `Account_balances_are_refreshed_when_the_next_month_is_selected`

Use separate `[Fact]` methods for enabled and disabled feature flags. Use `[Theory]` with `[InlineData]` for simple boundary cases. Boolean data is fine when it is itself the input under test and does not select setup or assertions.

Pass each related property check to `Assert.Multiple` as a separate delegate so failures are reported together.

```csharp
Assert.Multiple(
    () => Assert.Equal("required", error.Code),
    () => Assert.Equal("Name is required.", error.Message));
```
