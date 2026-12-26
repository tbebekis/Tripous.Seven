# ToDo

Manage tasks and their statuses in SQLite. The task module adds list filters, a status lookup, default values, and settings such as the default priority.

## Run

From the repository root with the .NET 10 SDK, run:

```bash
dotnet run --project "Desktop Demos/03-todo"
```

The SQLite file and `DbConnections.json` are stored in the application’s own directory under the current user’s application data.

The theme selector saves `Ui.Theme` in the System scope of `SYS_CONFIG`. A new profile starts in Dark. The language setting `Ui.Language` accepts a culture code such as `en-US` or `el-GR`.

## Startup and schema

The maximized `StartupMainWindow` shows the application title and owns early dialogs. The host prepares the default SQLite connection and database, applies the shared System Schema and then the application schema, and registers descriptors before showing the main window. [SchemaVersion1.cs](Data/Registry/SchemaVersion1.cs) creates `TodoStatus` and `TodoTask`. It seeds Open, In Progress, Waiting and Done through `StatementsAfter`. Each task references a status. Only Done starts with the integer-backed Boolean `IsDone` set to true. Tripous expands the schema tokens for strings, date/time and Boolean types for the provider.

If you used the earlier schema with `TodoTask.IsDone`, close the demo and remove the disposable `todo.db3` after saving any data you need. The next launch creates a fresh version 1 database.

## Code tour

- [RegistryVersion1.cs](Data/Registry/RegistryVersion1.cs) declares a `LookupDef` whose source is `TodoStatus`, value field is `Id` and display field is `Name`. `TodoTask.TodoStatusId` references that lookup so the form can offer the small status list in a dropdown.
- `LookupDef` describes the source. The runtime `LookupSource` loads the choices. Lookup definitions may also use SQL or enum values in other modules.
- The task list SELECT joins status to display its name and completion flag. [ToDoForm](ToDoForm.cs) starts Is Done at All when Show Completed Tasks is enabled and False otherwise. You can change the filter at any time. The `SelectDef` supplies filters for Title and Status text, a Due Date range, and the Is Done Boolean. All omits the filter, True includes every nonzero value and False includes zero or null.
- The `ModuleDef` connects the SELECT and the editable `TableDef` to `ToDoDataModule`. The `FormDef` connects each module to the desktop form. `ItemPage` builds the editors from field metadata, and the module operates on the `MemTable` rows underneath.
- [ToDoDataModule.cs](Data/DataModules/ToDoDataModule.cs) contains the task data rules. Saving a completed task sets `CompletedAt` once. Reopening it clears the timestamp. [ToDoStatusDataModule](Data/DataModules/ToDoStatusDataModule.cs) prevents changes to `IsDone` while tasks reference the status.
- **Application Settings** uses `ConfigDialog` and `SYS_CONFIG`. The registry declares the default priority, completed-task visibility and auto-open settings. The host reads the auto-open option at startup. Config resolves available values from user, company and system scopes before using the descriptor default.
- The sidebar offers task and status forms. The toolbar also provides modal ToDo, connection information, log controls and SQL logging.

This demo runs without application accounts. **Application Settings** offers only **System** scope and saves values for the local application.

## Try it

1. Open **Statuses** and review the seeded values. Open **ToDo**, add a task and choose a status from the dropdown.
2. Filter the list by status and due date. Try the Is Done filter with each available option.
3. Open **ToDo Modal** and compare it with the tab. Toggle SQL logging while applying a filter to see the generated statement.
4. Restart and check that the task is still present. To repeat setup, close the app and remove its disposable SQLite file and `DbConnections.json` from **ShowAppFolder**.

Next is [Password Manager](../04-password-manager/ReadMe.md), which adds a service for app-specific behavior and an import/export workflow.
