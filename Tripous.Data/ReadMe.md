# Tripous.Data

The Tripous data layer for schema versions, database providers, data modules and in-memory table trees.

The only Tripous project this library references is [Tripous](../Tripous/ReadMe.md). The system schema creates `SYS_LOG` even when the application uses no logging library.

## Code tour

- [Schema](Schema/) and [Registry](Registry/) define database versions and runtime descriptors.
- [DataModule.cs](DataModule.cs), [IDataModule.cs](IDataModule.cs) and [MemTable.cs](MemTable.cs) provide the data-entry runtime.
- [Db.cs](Db.cs) and [SqlProvider.cs](SqlProvider.cs) provide database configuration and provider behavior.
- [Json](Json/) contains data packets used by remote hosts and clients.
- [SysLogDataModule.cs](SysLogDataModule.cs) reads `SYS_LOG` and accepts a row callback for writes. Applications can use their own logger or the optional [database listener](../Tripous.Data.Logging/ReadMe.md).

Use [MiniCrm.Lib](../Samples/MiniCrm/MiniCrm.Lib/ReadMe.md) as a small example and [Tripous.Tests](../Tripous.Tests/ReadMe.md) for framework regression checks.

## JSON item packets

`JsonCommit` and `JsonGetRowDefaults` call `ValidateJsonItemTree` before restoring rows. The module name must match and every item table must appear exactly once, including empty details. Extra tables are rejected. Table order is immaterial. Names are compared case insensitively.

Each table needs a `Columns` array in server schema order, for example `[{"Name":"Id"},{"Name":"CustomerId"}]`. This order defines the positions in each row's `Data` array, including deleted rows. The server uses its own column types and expressions. A structural mismatch stops the commit before any rows are restored or saved.

Deploy the updated TripousJS bundle first and refresh cached clients. Older Seven clients that omit `Columns` cannot commit to the updated server.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous.Data"
```
