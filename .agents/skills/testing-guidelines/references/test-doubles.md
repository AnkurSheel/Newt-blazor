# Test doubles

Use a stub or a Moq setup for a fixed response. Prefer a stateful fake when later reads must reflect earlier writes. For time-dependent .NET code, inject a controlled `TimeProvider`.

Verify calls only when the interaction itself is the contract, such as publishing an event exactly once. When checking a calculated result, omit checks on intermediate reads and call order.
