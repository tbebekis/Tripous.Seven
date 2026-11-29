# Password Manager

Create a test vault and add fake credentials. This example covers the master password dialog, encrypted credential fields, the category lookup, lock and unlock, and encrypted import and export. Use disposable test data only.

## Run

From the CSharp directory, run:

```bash
dotnet run --project "Desktop Demos/04-password-manager"
```

The SQLite file and `DbConnections.json` are stored in the application’s own directory under the current user’s application data.
