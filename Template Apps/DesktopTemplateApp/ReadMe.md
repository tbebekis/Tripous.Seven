# Desktop Template App

Copy this project to start a Tripous desktop application with a toolbar, command sidebar, tabbed workspace, status bar, log and theme picker.

1. Rename the project, namespaces and Avalonia `x:Class` values. Set a unique `SysConfig.AppName` in `AppHost.Startup.cs` so the copy has its own connection settings and database.
2. Copy [TemplateLib](../TemplateLib/ReadMe.md) alongside the host. Describe tables in its `Registry/Schema.sql` and register them in `SchemaVersion1`. The desktop host applies the shared application schema after the System Schema.
3. Register data descriptors in TemplateLib and desktop forms in `AppHost.Forms.cs`. Use `AppHost.Commands.cs` to bind application commands to the sidebar or toolbar.

The first run offers to set up a database and asks for credentials for the first account, which has the God role, after the system schema is ready. The template initializes the localizer. [AppHost.Startup.cs](AppHost.Startup.cs) registers `DbLogListener` from [Tripous.Data.Logging](../../Tripous.Data.Logging/ReadMe.md) to write to `SYS_LOG`. To expose optional system modules such as log and users, register the module with `SystemDefs`, register its desktop form with `SystemFormDefs`, then add a command. The toolbar opens the standard Config dialog.

The theme selector saves the signed-in user’s theme in `SYS_CONFIG`. The System theme is the fallback, with Dark as the default. The user’s `AppUser.CultureCode` supplies the UI culture after sign-in.

In Debug, the application can sign in the only active account automatically. Enable **Require login in Debug** in Config to test the login dialog. Release prompts for credentials on subsequent starts.

The [RegBuilder reservation sample](../../Tools/RegBuilder.Sample/ReadMe.md) shows the same AppHost structure with schema and descriptors generated from annotated SQL.

## Run the template

From the repository root with the .NET 10 SDK:

```bash
dotnet run --project "Template Apps/DesktopTemplateApp"
```
