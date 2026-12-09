# MiniErp.Tests

Tests for the MiniErp schema and business workflows.

## Coverage

[MiniErpTests.cs](MiniErpTests.cs) contains end-to-end business tests through the data layer, including sales, purchases, inventory and posting. The tests prepare their own SQLite data. Run a focused scenario with `dotnet test "Samples/MiniErp/MiniErp.Tests" --filter "FullyQualifiedName~UpgradesVersionOneWithoutReplacingExistingData"`.

## Run the tests

From the repository root with the .NET 10 SDK:

```bash
dotnet test "Samples/MiniErp/MiniErp.Tests"
```
