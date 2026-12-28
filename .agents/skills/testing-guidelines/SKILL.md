---
name: testing-guidelines
description: Write, revise, and review automated tests for features and regressions. Includes xUnit, bUnit, EF Core, and test double guidance.
---

# Testing Guidelines

Read [testing strategy](references/testing-strategy.md) to choose the layer and [project conventions](references/project-conventions.md) for local terminology, tools, fixtures and verification steps. Check adjacent tests before adding coverage.

## Choose a behavior

- Identify the distinct regression each case catches. Strengthen weak assertions and consolidate or remove redundant cases after checking that every distinct outcome, boundary and error remains covered.
- Group tests by the behavior the primary assertion verifies. For example, group a filter that updates results with search tests and a filter that survives navigation with navigation tests. Keep a journey across features together when it verifies one integration outcome.
- Exercise behavior through public APIs. Skip trivial data holders, pass-through methods, and static labels. Test an internal algorithm directly only when isolation provides substantial diagnostic value.

## Verify every new or materially changed test

1. Demonstrate that the test fails for the regression it protects against. For a bug fix, run it before the fix. For working behavior, temporarily introduce a realistic defect in an isolated local copy, such as dropping a query filter or skipping a UI refresh. Protect existing user edits and snapshot baselines.
2. Run the affected test and inspect the failure. Confirm the intended assertion catches the defect. Build failures, unrelated exceptions and deliberately changing an expected value do not count. For theories, demonstrate detection for each distinct behavior or boundary. One defect may verify several cases if each failure is confirmed.
3. If the test still passes, investigate and strengthen it, then repeat. Always undo only the temporary defects and their generated changes, even if the run fails. Rerun against the correct implementation and confirm the tests pass.
4. Report the cases verified, the defect used and the passing rerun. Identify any unverified cases and the specific blocker. Treat outstanding verification as incomplete. Changes to assertions, setup, inputs or interactions that affect coverage are material. Pure renames and moves with identical behavior only need a passing rerun.

## Shared conventions

- Write each test name as a plain-English sentence that makes sense without the class name or specialized knowledge. Put the outcome first, followed by the condition when useful. Follow the project's naming style. See [test naming examples](references/xunit.md#test-names).
- Use one Arrange, Act, Assert sequence. Setup may establish prior state. Split journeys at each transition that needs its own assertion.
- Keep scenario inputs visible and move incidental defaults into helpers. Create only the state each test needs. Use fixed dates or a controlled clock. Keep network and filesystem access out of unit tests.
- Keep branches and loops out of tests. Write separate tests for enabled and disabled flag states. Parameterize cases only when the inputs and expected values vary while the test logic stays the same.
- Assert one logical outcome. Check relevant properties individually and group related checks with `Assert.Multiple` in xUnit or the framework's equivalent when available. Check both code and message when the error contract exposes both.
- Reserve whole-object equality for equality behavior. For a dedicated mapping test, check complete structural equivalence.

## Specialized guidance

- For facts, theories, and grouped assertions, see [xUnit](references/xunit.md).
- For user interactions and their visible outcomes, see [bUnit](references/bunit.md).
- For database isolation and persistence, see [EF Core](references/ef-core.md).
- For dependency setup and interaction checks, see [test doubles](references/test-doubles.md).
