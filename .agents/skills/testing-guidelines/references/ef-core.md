# EF Core repository tests

For SQLite in-memory tests, isolate each test's database and keep a connection open across setup, execution, and verification. Closing the last connection destroys the database.

Verify writes through a fresh `DbContext`. The original context can return a tracked entity even when the change was never saved.

Keep repository tests under the feature that owns the query. Use a temporary SQLite file per test for migrations and reopening scenarios. Dispose all connections and clean up the file afterward.

- Migration tests should run real migrations against an empty database and a supported earlier schema containing representative data. Check that the upgraded data remains usable.
- Persistence journeys should use production service registration, write through public services, dispose the provider and read through a new provider using the same file. Group the test with the feature whose persisted outcome it verifies.
