# EF Core repository tests

For SQLite in-memory tests, isolate each test's database and keep a connection open across setup, execution, and verification. Closing the last connection destroys the database.

Verify writes through a fresh `DbContext`. The original context can return a tracked entity even when the change was never saved.
