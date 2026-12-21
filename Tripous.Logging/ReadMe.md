# Tripous.Logging

Application logging infrastructure shared by Tripous hosts.

This library references [Tripous](../Tripous/ReadMe.md) and works independently of the data layer. A host using only `FileLogListener` needs no database provider.

## Code tour

[Logger.cs](Logger.cs) is the host entry point. [LogListener.cs](LogListener.cs) defines listener behavior and [FileLogListener.cs](FileLogListener.cs) provides a file sink. Hosts select and register their listeners during startup. For database logging, reference [Tripous.Data.Logging](../Tripous.Data.Logging/ReadMe.md) in the host.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous.Logging"
```
