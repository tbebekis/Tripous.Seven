# MiniErp.Common

Business contracts and value types shared across MiniErp hosts and clients.

## Code tour

- [IPriceResolver.cs](IPriceResolver.cs) and [PriceResult.cs](PriceResult.cs) describe pricing requests and results.
- [ITaxResolver.cs](ITaxResolver.cs) and [TaxComponent.cs](TaxComponent.cs) describe tax resolution.
- [ProductUnits.cs](ProductUnits.cs) and [Enums](Enums/) provide shared definitions.

See [MiniErp.Lib](../MiniErp.Lib/ReadMe.md) for the implementations and data modules.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Samples/MiniErp/MiniErp.Common"
```
