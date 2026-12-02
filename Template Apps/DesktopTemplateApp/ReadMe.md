# Desktop Template App

Copy this project to start a Tripous desktop application with a toolbar, command sidebar, tabbed workspace, status bar, log and theme picker.

1. Rename the project, namespaces and Avalonia `x:Class` values. Set a unique `SysConfig.AppName` in `AppHost.Startup.cs` so the copy has its own connection settings and database.
2. Describe application tables in `Registry/Schema.sql`. Register each table in `SchemaVersion1`, then register and execute the application schema from `ApplyApplicationSchema`. Use `SampleData.Load` for optional initial rows.
3. Use `AppHost.Forms.cs` to register data descriptors and then desktop forms. Use `AppHost.Commands.cs` to register application commands and add them to the sidebar groups or toolbar.

The first run offers to set up a database and asks for credentials for the first account, which has the God role, after the system schema is ready. The template initializes the localizer and database log. To expose optional system modules such as log and users, register the module with `SystemDefs`, register its desktop form with `SystemFormDefs`, then add a command. The toolbar opens the standard Config dialog.

The theme selector saves the signed-in user’s theme in `SYS_CONFIG`. The System theme is the fallback, with Dark as the default. The user’s `AppUser.CultureCode` supplies the UI culture after sign-in.

In Debug, the application can sign in the only active account automatically. Enable **Require login in Debug** in Config to test the login dialog. Release prompts for credentials on subsequent starts.

Run from the CSharp directory with:

```bash
dotnet run --project "Template Apps/DesktopTemplateApp"
```
