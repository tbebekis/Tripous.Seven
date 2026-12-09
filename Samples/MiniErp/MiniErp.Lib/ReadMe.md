# MiniErp.Lib

The ERP data and business layer used by the direct hosts and the Web API.

## Code tour

- [Registry](Registry/) contains schema versions and the data descriptors for modules, lookups and locators.
- [DataModules](DataModules/) contains the business rules that drive data entry and document workflows.
- [DocumentHandlers](DocumentHandlers/) contains document actions.
- [SampleData.cs](SampleData.cs) is an entry point for sample data.
- [MiniErp.Tests](../MiniErp.Tests/ReadMe.md) exercises the logic against temporary databases.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Samples/MiniErp/MiniErp.Lib"
```
