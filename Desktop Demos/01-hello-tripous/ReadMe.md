# Hello Tripous

Start with an Avalonia window, the Tripous toolbar and log, and an owned modal dialog. Click **Say Hello**, **Open Dialog**, and **Clear Log**. This sample needs no database.

## Run

From the repository root with the .NET 10 SDK, run:

```bash
dotnet run --project "Desktop Demos/01-hello-tripous"
```

The theme selector saves the chosen theme in `AppSettings.json` in the application data folder. The next run restores it. A new profile starts in Dark.

## Code tour

- `Program.cs` configures the Avalonia app builder and starts the desktop lifetime. On Linux it keeps the menu inside the application window.
- `App.axaml` loads the Fluent and Tripous desktop styles. `App.axaml.cs` registers global exception handling and assigns the main window to the Avalonia lifetime and to `Ui.MainWindow`, which gives Tripous dialogs their owner.
- `MainWindow.axaml` describes the menu, toolbar, status bar, content and log. The window's code-behind initializes `LogBox`, builds toolbar buttons with `ToolBar`, and connects menu items and buttons to the same methods.
- `AboutDialog.axaml` and its code-behind show an owned `DialogWindow`. The Close button sets its modal result.

## Try it

1. Run the demo and check that it opens in Dark. Switch to Light and back with the theme selector.
2. Choose **Say Hello** from the menu and then the toolbar. Check the message dialog, log entry and status text.
3. Open **About**, close it, and clear the log. Choose **Exit** to close the application.

Continue with [Notes](../02-notes/ReadMe.md) for the first database and data-entry form.
