# Tripous.Tests

Framework regression tests for Tripous and its data, logging and remote components.

## Run a focused check

Use `dotnet test Tripous.Tests --filter "FullyQualifiedName~SqlProviderTests"` to run the SQL-provider fixtures. The application-specific workflow tests live with their samples, for example [MiniErp.Tests](../Samples/MiniErp/MiniErp.Tests/ReadMe.md).

## Run the tests

From the repository root with the .NET 10 SDK:

```bash
dotnet test "Tripous.Tests"
```
