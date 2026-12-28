# Testing pyramid

Choose the lowest layer that can reliably expose the regression. Add a higher-level case when it catches a distinct failure in how the parts work together. Use risk and behavior to determine coverage without fixed test-count ratios.

| Layer         | Preferred coverage                                                                             |
|---------------|------------------------------------------------------------------------------------------------|
| Business      | Unit tests for calculations, validation, eligibility and error handling                        |
| Data          | Real SQLite integration tests for constraints, filtering, ordering and persistence             |
| UI algorithms | Focused unit tests for complex transformations such as chart gap handling                      |
| UI journeys   | Page-level bUnit interactions with real child components and mocked service boundaries         |
| Startup       | Fresh and upgraded databases, production service registration and persistence across reopening |
| MAUI host     | Minimal device or desktop smoke checks for launch, WebView and platform integration            |

For example, cover account eligibility boundaries in the business layer. In the UI, exercise correction and retry after the service rejects an ineligible account. Repeating the entire eligibility matrix through the UI adds little value.

The CI test selection excludes the MAUI host. Use the Windows release smoke checklist in docs/guidelines/windows-release-smoke.md and report platform checks separately.
