# Tripous.Tests

Framework regression tests for Tripous and its data, logging and remote components.

[LogEntryTests](LogEntryTests.cs) checks that `Tripous.Data` and `Tripous.Logging` remain independent. [SystemSchemaIntegrationTests](SystemSchemaIntegrationTests.cs) exercises [Tripous.Data.Logging](../../Tripous.Data.Logging/ReadMe.md) by writing and filtering `SYS_LOG` entries. See [integration test setup](IntegrationTests.md) for disposable server targets.

## Run a focused check

[DataModuleCommitTests](DataModuleCommitTests.cs) covers invalid item packets and foreign detail rows. [TableSetTests](TableSetTests.cs) checks batch rollback and delete events. [SqlStoreLoggingTests](SqlStoreLoggingTests.cs) verifies the number of ownership queries for 250 details. [RowVersionTests](RowVersionTests.cs) covers version checks for local and remote deletion, including a concurrent change to a detail.

Run these checks against temporary SQLite databases with the following command.

```bash
dotnet test Tests/Tripous.Tests --filter "FullyQualifiedName~DataModuleCommitTests|FullyQualifiedName~TableSetTests|FullyQualifiedName~SqlStoreLoggingTests|FullyQualifiedName~RowVersionTests"
```

Use `dotnet test Tests/Tripous.Tests --filter "FullyQualifiedName~SqlProviderTests"` to run the SQL-provider fixtures. The application-specific workflow tests live with their samples, for example [MiniErp.Tests](../../Samples/MiniErp/MiniErp.Tests/ReadMe.md).

## Run the tests

From the repository root with the .NET 10 SDK:

```bash
dotnet test "Tests/Tripous.Tests"
```
