# MiniErp.App

The direct Avalonia desktop host for MiniErp. It opens the ERP workspace and works with the database connection configured for the application.

## First run

Follow the startup prompts to select a connection, create the initial account and load the optional sample data. Open **Sales Orders** to start with the demonstration draft. The [MiniErp guide](../ReadMe.md#run-the-samples-in-development) covers the other hosts and the order-to-receipt workflow.

The host owns startup and the workspace. [MiniErp.Lib](../MiniErp.Lib/ReadMe.md) supplies the ERP data modules and [MiniErp.Desktop](../MiniErp.Desktop/ReadMe.md) adds the desktop forms.

[AppHost.Startup.cs](AppHost/AppHost.Startup.cs) registers `DbLogListener` from [Tripous.Data.Logging](../../../Tripous.Data.Logging/ReadMe.md) after database setup. The listener writes to `SYS_LOG` on the selected connection.

## Run

From the repository root with the .NET 10 SDK:

```bash
dotnet run --project "Samples/MiniErp/MiniErp.App"
```
