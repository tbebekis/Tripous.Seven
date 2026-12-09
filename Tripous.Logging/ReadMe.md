# Tripous.Logging

Application logging infrastructure shared by Tripous hosts.

## Code tour

[Logger.cs](Logger.cs) is the host entry point. [LogListener.cs](LogListener.cs) defines listener behavior and [FileLogListener.cs](FileLogListener.cs) provides a file sink. Hosts select and register their listeners during startup. Database logging is provided by [DbLogListener.cs](../Tripous.Data/DbLogListener.cs) in Tripous.Data.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous.Logging"
```
