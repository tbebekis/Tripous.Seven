# Tripous.Data.Logging

This optional library connects [Tripous.Logging](../Tripous.Logging/ReadMe.md) to [Tripous.Data](../Tripous.Data/ReadMe.md). Each library can also be used independently.

## Register the database listener

Reference `Tripous.Data.Logging` in the host. Call `Logger.Initialize()` once at startup. Register the listener when the connection and system schema are ready, as in [MiniCrm.App](../Samples/MiniCrm/MiniCrm.App/AppHost/AppHost.Startup.cs).

```csharp
using Tripous.Data.Logging;
using Tripous.Logging;

Logger.Initialize();

// After connection registration and schema setup
DbLogListener Listener = new(Connection.Name);
Listener.Register();
```

[DbLogListener](DbLogListener.cs) maps each entry to a `SYS_LOG` row. It uses a separate module and transaction for each write. Registering the system log form is optional.

Every column in `SYS_LOG` except `Id` starts with `Log`. The module keeps its existing filter names. For example, the `DayOfMonth` filter uses `LogDayOfMonth`, and the `Scope` filter uses `LogScope`.
