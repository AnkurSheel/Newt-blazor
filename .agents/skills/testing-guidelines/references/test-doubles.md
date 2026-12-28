# Test doubles

Declare mocks and configure responses in the owning test. Share setup within a fixture only when every case needs the same behavior. Register only dependencies needed by the scenario or required by the rendered component tree. Keep scenario-specific responses out of shared registration helpers.

Use a stub or a Moq setup for a fixed response. Prefer a stateful fake when later reads must reflect earlier writes. For time-dependent .NET code, inject a controlled `TimeProvider`.

Verify calls only when the interaction itself is the contract, such as publishing an event exactly once. When checking a calculated result, omit checks on intermediate reads and call order.
