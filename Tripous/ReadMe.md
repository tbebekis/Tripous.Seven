# Tripous

Core Tripous services and types shared by the data, desktop and web libraries.

## Code tour

- [Commands](Commands/) defines command descriptors and access-checked execution.
- [Security](Security/) defines users, access levels and session context.
- [Localization](Localization/) and [TypeStore.cs](TypeStore.cs) provide localized text and runtime type discovery.
- [Sys.cs](Sys.cs), [SysConfig.cs](SysConfig.cs) and [Json.cs](Json.cs) expose the common application helpers.

See the [repository conventions](conventions.md) and [framework tests](../Tripous.Tests/ReadMe.md).

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous"
```
