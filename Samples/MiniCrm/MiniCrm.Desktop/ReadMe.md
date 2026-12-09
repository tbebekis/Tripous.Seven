# MiniCrm.Desktop

This library contains the desktop UI code shared by [MiniCrm.App](../MiniCrm.App/ReadMe.md) and [MiniCrm.RemApp](../MiniCrm.RemApp/ReadMe.md).

Both projects use the same `MainWindow`, defined in `MainWindow.axaml` and `MainWindow.axaml.cs`. It provides the sidebar, toolbar, form tabs, log pane, and status bar. Place desktop UI code used by both applications in this library.

Each application's `AppHost` handles startup, prepares the commands for the shared window, and supplies the form data source. `MiniCrm.App` uses a direct database connection, and `MiniCrm.RemApp` uses the Web API.

## Build and exercise the shared workspace

```bash
dotnet build Samples/MiniCrm/MiniCrm.Desktop
```

Start either desktop host to exercise the workspace. [MainWindow.axaml](MainWindow.axaml) defines the shell layout. [MainWindow.axaml.cs](MainWindow.axaml.cs) connects the toolbar and pager handlers to each host's command callbacks.
