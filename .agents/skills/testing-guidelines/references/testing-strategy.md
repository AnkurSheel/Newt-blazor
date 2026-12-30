# Testing pyramid

Choose the lowest layer that can reliably expose the regression. Add a higher-level case when it catches a distinct failure in how the parts work together. Use risk and behavior to determine coverage without fixed test-count ratios.

| Behavior                                         | Where to test it                                                             |
|--------------------------------------------------|------------------------------------------------------------------------------|
| Calculations, validation and error handling      | Unit tests that exercise the rule directly                                   |
| Constraints, filtering, ordering and persistence | Integration tests against a database that supports the behavior under test   |
| Complex presentation logic                       | Focused unit tests for transformations such as sorting search results        |
| User interactions                                | Component or page tests that exercise visible changes and feedback           |
| Startup and upgrades                             | Integration tests for configuration, migrations and reopening persisted data |
| Platform integration                             | Smoke tests on each supported runtime or device                              |

For example, test the accepted and rejected lengths of a name in unit tests. In the UI, verify that a user can correct a rejected name and retry. Repeating every length boundary through the UI adds little value.
