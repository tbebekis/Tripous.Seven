# MiniCrm.Desktop

This library contains the desktop UI code shared by [MiniCrm.App](../MiniCrm.App/ReadMe.md) and [MiniCrm.RemApp](../MiniCrm.RemApp/ReadMe.md).

Both projects use the same `MainWindow`, defined in `MainWindow.axaml` and `MainWindow.axaml.cs`. It provides the sidebar, toolbar, form tabs, log pane, and status bar. Place desktop UI code used by both applications in this library.

Each application's `AppHost` handles startup, prepares the commands for the shared window, and supplies the form data source. `MiniCrm.App` uses a direct database connection, and `MiniCrm.RemApp` uses the Web API.
