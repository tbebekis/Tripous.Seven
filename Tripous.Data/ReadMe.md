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

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous.Data"
```
