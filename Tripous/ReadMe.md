# Tripous

Core Tripous services and types shared by the data, desktop and web libraries.

[Tripous.Data](../Tripous.Data/ReadMe.md) and [Tripous.Logging](../Tripous.Logging/ReadMe.md) both reference this core library. The optional [Tripous.Data.Logging](../Tripous.Data.Logging/ReadMe.md) project connects them. See the [framework library table](../ReadMe.md#framework-libraries) for the full dependency list.

## Code tour

- [Commands](Commands/) defines command descriptors and access-checked execution.
- [Security](Security/) defines users, access levels and session context.
- [Localization](Localization/) and [TypeStore.cs](TypeStore.cs) provide localized text and runtime type discovery.
- [Sys.cs](Sys.cs), [SysConfig.cs](SysConfig.cs) and [Json.cs](Json.cs) expose the common application helpers.

See the [repository conventions](conventions.md) and [framework tests](../Tests/Tripous.Tests/ReadMe.md).

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous"
```
