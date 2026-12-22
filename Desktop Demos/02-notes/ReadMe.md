# Notes

Create, edit, pin and filter notes. The sample provisions a local SQLite database and shows the path from `SchemaVersion1` through the module and form definitions to the data-entry UI. Open **Notes Modal** to see the same form in a dialog.

## Run

From the repository root with the .NET 10 SDK, run:

```bash
dotnet run --project "Desktop Demos/02-notes"
```

The SQLite file and `DbConnections.json` are stored in the application’s own directory under the current user’s application data.

The theme selector saves `Ui.Theme` in the System scope of `SYS_CONFIG`. A new profile starts in Dark. The language setting `Ui.Language` accepts a culture code such as `en-US` or `el-GR`.

## Startup and database

`AppHost.Startup.cs` uses the maximized `StartupMainWindow` to show the application title and own early dialogs. It loads or creates the default connection, provisions SQLite, registers and applies the schema, scans loaded assemblies through `TypeStore`, and registers descriptors and commands before opening the visible window. **ShowAppFolder** opens the directory containing `DbConnections.json` and `notes.db3`.

[SchemaVersion1.cs](Data/Registry/SchemaVersion1.cs) registers the `CREATE TABLE Note` statement in `SchemaVersion.Tables`. Tripous expands provider tokens such as `@NVARCHAR`, `@DATE_TIME`, `@BOOL` and `@NOT_NULL` into SQL for the selected engine. `IsPinned` is an integer-backed Boolean. The list groups all nonzero values together so a pinned note with `-1` still appears first. A version can also register views and statements to run before or after object creation.

## Follow one note from SQL to the form

| Source | What to look for |
| --- | --- |
| [Registry.cs](Data/Registry/Registry.cs) | The entry points that register schema versions and descriptors. |
| [RegistryVersion1.cs](Data/Registry/RegistryVersion1.cs) | A hand-written `ModuleDef` selects `NotesDataModule` by class name and defines the list SQL. Its `SelectDef` sets a Title Contains filter and a CreatedAt Between filter. |
| [RegistryVersion1.cs](Data/Registry/RegistryVersion1.cs) | The `TableDef` declares the key, title, memo body, dates and pin flag. Field flags drive required fields, search and read-only editors. The `FormDef` connects the desktop form to the Note module. |
| [NotesDataModule.cs](Data/DataModules/NotesDataModule.cs) | Insert defaults, audit timestamps and the `Edited` hook live with the data. A new note has equal UTC timestamps and starts unpinned. Opening an existing note for edit sets `UpdatedAt`, and Save persists it. |

The list SELECT shapes the grid. The table descriptor shapes the editable item and its fields. The sidebar and content area each use an `AppFormPagerHandler`. The sidebar hosts the command tree, while the content handler opens the registered `DataForm` as a tab. **Notes Modal** opens the same form definition through `AppFormDialog`.

## Try it

1. Add a note, fill in Title and Body, and save. Check that Created At and Updated At match and both controls are read-only.
2. Reopen the note, pin it, and save. Confirm that Created At is preserved and Updated At has advanced.
3. Try the title and date filters, then open **Notes Modal** to compare the same form in a dialog.
4. Restart to check persistence. Delete a disposable note through the form.

To repeat first-run setup, close the demo and remove its disposable SQLite file and connection settings from the application folder. The next run provisions them again. Continue with [ToDo](../03-todo/ReadMe.md) for a reference table and lookup.
