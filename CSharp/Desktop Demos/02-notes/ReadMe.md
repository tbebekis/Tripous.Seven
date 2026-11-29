# Notes

Create, edit, pin and filter notes. The sample provisions a local SQLite database and shows the path from `SchemaVersion1` through the module and form definitions to the data-entry UI. Open **Notes Modal** to see the same form in a dialog.

## Run

From the CSharp directory, run:

```bash
dotnet run --project "Desktop Demos/02-notes"
```

The SQLite file and `DbConnections.json` are stored in the application’s own directory under the current user’s application data.
