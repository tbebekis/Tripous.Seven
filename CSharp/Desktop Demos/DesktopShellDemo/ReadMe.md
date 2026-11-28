# Desktop Shell Demo

This demo shows the standard Tripous desktop application layout. You can use this layout as a starting point and design your own shell. `AppHost` shows a maximized `StartupMainWindow` and an owned Please Wait window while loading the local connection settings. The main window has an icon toolbar, a command tree grouped into folders, a status bar, a tabbed workspace, and a log.

## Run

From the CSharp directory, run:

```bash
dotnet run --project "Desktop Demos/DesktopShellDemo"
```

On first launch, the demo asks whether to set up a database. Choose **Yes** to open **Database Connection**, or **No** to exit. The dialog proposes a SQLite file in the local application data directory. You can select a different provider and enter its connection details. **Cancel** exits setup.

**Test Connection** checks the target and can fail when the database does not exist yet. **OK** creates a missing database when the selected provider supports creation, applies the Tripous system schema, and saves the connection when setup succeeds. The provider account needs permission to create the database and tables. For a provider that cannot create databases, connect to an existing dedicated demo database. `SampleData.Load()` runs after the schema is ready and currently has no rows to add.

With a saved connection, startup skips the first-run database prompt and checks the database and schema. Connection edits saved from inside the running application take effect on restart.

After the schema is ready, an empty account table opens **First Application Run**. Enter the administrator's full name, user name, and password twice. Saving creates the account and signs it in. Cancel exits the demo. The database stores a salted password hash. The user profile viewer exposes profile data only.

Subsequent Release runs show **Login**. In a Debug run, the demo can sign in the sole active account automatically. Set `TRIPOUS_DESKTOP_DEMO_DEBUG_USER` in the Rider run configuration to select a specific active development user. A named development user is required for auto-login when the database has several active accounts. In **Config** on the toolbar, a system administrator can enable **Require login in Debug** (`UseUsers`) to test the login prompt on the next run.

The **System** folder opens **AppUsers**, **Languages**, **ResourceStrings**, **Company**, and **Log**. **ResourceStrings** shows a column for each active language, with English source strings read-only. **Setup** opens the stored settings and number series tables. Use the **Config** toolbar button to change settings by scope. The toolbar also clears or toggles the log and toggles the sidebar.

The demo stores `DbConnections.json` in the current user's application data directory under `Tripous.DesktopShellDemo`. The file contains the connection string, including any credentials you enter. The demo keeps it outside the repository.

Under **Demo**, use **Open Tab** and **Open Modal** to display the same `AppForm` through `AppFormPagerHandler` and `AppFormDialog`. `AppHost.Ui.cs` coordinates the forms and both tab controls through `AppFormPagerHandler`. The demo installs `DesktopExceptionHandler` for global exception handling and routes application messages through `LogBox` to `edtLog`. It also loads the shared Tripous desktop styles. The toolbar theme selector offers **Default** (system theme), **Light**, and **Dark**. The demo starts in Dark.
