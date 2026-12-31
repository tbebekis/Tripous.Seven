# MiniErp.Tests

Tests for the MiniErp schema and business workflows.

## Coverage

[MiniErpTests.cs](MiniErpTests.cs) contains end-to-end business tests through the data layer, including sales, purchases, inventory and posting. The tests prepare their own SQLite data. Run a focused scenario with `dotnet test "Samples/MiniErp/MiniErp.Tests" --filter "FullyQualifiedName~UpgradesVersionOneWithoutReplacingExistingData"`.

The registration tests check all five [MiniErp.RemoteOps](../MiniErp.RemoteOps/ReadMe.md) operation names, their handler types and repeated initialization.

## Run the tests

From the repository root with the .NET 10 SDK:

```bash
dotnet test "Samples/MiniErp/MiniErp.Tests"
```

## Web document calculations

With Node.js 24 and the sibling TripousJS checkout used by the web projects, run

```bash
node --test --test-isolation=none Samples/MiniErp/MiniErp.Tests/document-form.test.cjs
```

These tests use the shared WebApp and WebRemApp form with TripousJS data rows and controlled AJAX replies. They cover automatic calculation, rapid edits, row deletion, saving during a request, cancellation, retry and read-only forms. The .NET suite checks server calculations against SQLite.
