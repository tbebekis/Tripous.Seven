# Mini CRM

MiniCrm.App is a classic desktop client-server application. The Avalonia client connects directly to the configured database through Tripous. The sample manages customers, contacts and activities and demonstrates how Tripous handles startup, sign-in, settings and standard system forms.

## Run

From the repository root, run:

```bash
dotnet run --project "Samples/MiniCrm/MiniCrm.App"
```

## First run

Choose **Yes** to set up a database and select a provider in **Database Connection**. SQLite is offered by default. Choose **No** or **Cancel** to exit. An existing database can be used if the selected provider does not support database creation through Tripous. Use a database dedicated to this sample.

The host applies the system and CRM schemas and adds example customers, contacts, activities and activity types. A new account table prompts for credentials for the first account, which has the God role. On subsequent Release runs the login dialog is shown. In Debug, the sole active account can be selected automatically. Set `TRIPOUS_MINI_CRM_DEBUG_USER` to select a particular development account, or turn on **Use Users** in Config to exercise the login dialog.

Open **Customers**, select a sample customer and inspect its **Contact** and **Activity** detail grids. Open **Activities** to try the locator fields and the **Activity Type** lookup. Use **Application Settings** to change the default activity type.

## Projects

[MiniCrm.Lib](../MiniCrm.Lib/ReadMe.md) owns the schema, sample data and data registrations. Its registry defines the modules, list queries and filters, lookup sources, locators and shared application settings.

`MiniCrm.App` calls the library's registry at startup. Its `AppHost` selects the desktop forms, registers the shell commands for the signed-in session and declares desktop-specific settings.

## How startup fits together

`AppHost.Startup.cs` shows a maximized startup window while it checks connection settings and prepares the database. It applies the system and CRM schema domains, then calls `SampleData.Load`. The sample rows and installation marker are committed together so repeated launches preserve the existing records. The host then registers `DbLogListener` from [Tripous.Data.Logging](../../../Tripous.Data.Logging/ReadMe.md) to write entries to `SYS_LOG`. It installs the localizer, scans types and registers data descriptors before desktop forms. It registers commands for the signed-in session before showing the main window.

[Schema.sql](../MiniCrm.Lib/Registry/Schema.sql) describes the application tables. [SchemaVersion1.cs](../MiniCrm.Lib/Registry/SchemaVersion1.cs) registers one table per method in dependency order. The system tables are supplied by the shared System Schema.

## Follow the relationships

| Feature | Example |
| --- | --- |
| Master-detail | Customer owns Contact and Activity detail rows. The same Contact and Activity tables also have standalone modules and forms. |
| Lookup | Activity Type offers the small, seeded list of Call, Email, Meeting and Task. The stored value is the type ID. |
| Locator | Search for Customer by code or name and Contact by first or last name. A locator returns the referenced ID and can fill related display fields through the join mappings. |
| Code provider | The customer primary key is Id. The visible Code comes from the `CUSTOMER` series in `SYS_NUMBER_SERIES`. The example data reserves `C-0001` and `C-0002`, and the next sample customer starts at `C-0003`. |
| Date and time | Activities show separate date and time controls and columns. Both use the same `ActivityDate` field, including in the Customer detail grid. |
| List filters | Customers can be filtered by code, name, city or active status. Contacts have customer, surname and primary-contact filters. Activities offer customer, contact, date, type and closed-status filters. |

In [RegistryVersion1.cs](../MiniCrm.Lib/Registry/RegistryVersion1.cs), compare the locator result fields with the target `TableDef.AddJoin` definitions. The target reference field stores the selected ID. The projected joined fields supply names and codes to the locator editor. Follow the customer details from the customer module's table definition to the separate Contact and Activity list modules. [AppDataModule.cs](../MiniCrm.Lib/DataModules/AppDataModule.cs) contains row defaults, including the configured activity type.

## Shell, settings and language

The sidebar groups commands under General, System, Setup and CRM. The form pager hosts the data forms. The main window is shared with the RemApp through [MiniCrm.Desktop](../MiniCrm.Desktop/ReadMe.md). After login, the host loads the form definitions into a session registry from local PascalCase JSON.

**Application Settings** opens the shared `ConfigDialog`. The default activity type applies to new activities. To share account preferences with the RemApp in Rider, select **MiniCrm.App (Shared Database)**.

Admins and God users can create an active standard account from **System → Application Users → Home → Create User**.

The toolbar saves the selected theme in the signed-in user’s settings. The System theme serves as a fallback, with Dark as the default. The sign-in culture comes from the user account.

On a fresh language catalog, the sample adds English and Greek and a translated Customers caption. Open **String Resources** to inspect the example. Sign in with the Greek culture to see the translated caption. The system log form displays messages written through the database log listener.

## Users and permissions

Tripous stores application accounts in `SYS_APP_USER`. The first account created during provisioning has the **God** role. Sign-in requires an active account, including when using the Debug sign-in shortcut. The application supplies the signed-in user through `UserContext` so that commands and data modules can check the user's role.

- **Change Password** under **General** is for the signed-in user. It asks for the current password and confirmation of the new one.
- **Change Password** in the **Application Users** Home menu is for Admin and God users. Open the target user's record in the item part to enable the action. The dialog asks for the new password and its confirmation, and the account service checks the acting user's privileges before saving.

| Location | Available only to Admin and God |
| --- | --- |
| System | Application Users, Languages, String Resources, System Log |
| Setup | Connection Info, Number Series |
| Toolbar | Log Sql |

The command registry checks these roles when building the sidebar and authorizing command execution. The system data modules also check access when opened. **Application Settings** is available to signed-in users, with system and company settings restricted to Admin and God.

## Try it

1. Start with a fresh connection profile. Exercise **No** and **Cancel** before provisioning. Then accept the connection and create a test administrator.
2. Open a seeded customer and check its two detail grids. Add a disposable customer and confirm the generated code.
3. Add an activity, use the customer or contact locator, and select an activity type. Save, reopen and verify the references and details.
4. Try a list filter. Update the default activity type in Config and check the next activity.
5. Restart using the saved connection. Verify that the sample rows appear only once, then test sign-in with login enabled.

## Other MiniCrm hosts

See the [sample guide](../ReadMe.md#run-the-samples-in-development) for direct web and remote startup. To run the desktop and remote hosts against the same sample data, follow the [shared-database setup](../MiniCrm.RemApp/ReadMe.md#run-both-projects-in-rider).
