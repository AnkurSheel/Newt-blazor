---
name: testing-guidelines
description: Write, revise, and review automated tests for features and regressions. Includes xUnit, bUnit, EF Core, and test double guidance.
---

# Testing Guidelines

Read [project conventions](references/project-conventions.md) for local fixtures and helpers. Check adjacent tests before adding coverage.

## Choose a behavior

- Add a case only when it can catch a distinct regression in an outcome, boundary, or error. For a bug, confirm the test fails for the expected reason before the fix and passes afterward.
- Exercise behavior through public APIs. Skip trivial data holders, pass-through methods, and static labels. Test an internal algorithm directly only when isolation provides substantial diagnostic value.

## Shared conventions

- Name the outcome first, followed by the condition when useful. Capitalize only the first word and separate words with underscores, as in `Submission_is_rejected_when_the_name_is_empty`.
- Use one Arrange, Act, Assert sequence. Setup may establish prior state. Split journeys at each transition that needs its own assertion.
- Keep scenario inputs visible and move incidental defaults into helpers. Create only the state each test needs. Use fixed dates or a controlled clock. Keep network and filesystem access out of unit tests.
- Keep branches and loops out of tests. Write separate tests for enabled and disabled flag states. Parameterize cases only when the inputs and expected values vary while the test logic stays the same.
- Assert one logical outcome. Check relevant properties individually and group related checks with `Assert.Multiple` in xUnit or the framework's equivalent when available. Check both code and message when the error contract exposes both.
- Reserve whole-object equality for equality behavior. For a dedicated mapping test, check complete structural equivalence.

## Specialized guidance

- For facts, theories, and grouped assertions, see [xUnit](references/xunit.md).
- For component interactions and rendered state, see [bUnit](references/bunit.md).
- For database isolation and persistence, see [EF Core](references/ef-core.md).
- For dependency setup and interaction checks, see [test doubles](references/test-doubles.md).
