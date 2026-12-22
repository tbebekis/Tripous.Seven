# Tripous.Logging

Application logging infrastructure shared by Tripous hosts.

This library references [Tripous](../Tripous/ReadMe.md) and works independently of the data layer. A host using only `FileLogListener` needs no database provider.

## Code tour

[Logger.cs](Logger.cs) is the host entry point. [LogListener.cs](LogListener.cs) defines listener behavior and [FileLogListener.cs](FileLogListener.cs) provides a file sink. Hosts select and register their listeners during startup. For database logging, reference [Tripous.Data.Logging](../Tripous.Data.Logging/ReadMe.md) in the host.

## Logging from a listener

The logger tracks listener instances by reference. When A logs while handling an entry, the new entry goes to the other listeners. If B handles that entry and logs again, both A and B are excluded from that branch. Independent callers still reach all registered listeners. This prevents cycles but places no limit on how many messages a listener can produce.

Each queued delivery carries its own immutable path. Child tasks inherit the path through `ExecutionContext` unless its flow is suppressed. `SyncedLogListener` also carries the path explicitly into posted callbacks. `Logger.Flush()` waits for work already queued when called. Posted callbacks and later entries can still be pending.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous.Logging"
```
