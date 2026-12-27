# xUnit

Use separate `[Fact]` methods for enabled and disabled feature flags. Use `[Theory]` with `[InlineData]` for simple boundary cases. Boolean data is fine when it is itself the input under test and does not select setup or assertions.

Pass each related property check to `Assert.Multiple` as a separate delegate so failures are reported together.

```csharp
Assert.Multiple(
    () => Assert.Equal("required", error.Code),
    () => Assert.Equal("Name is required.", error.Message));
```
