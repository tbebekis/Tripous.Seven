# Mini CRM

Work with customers, contacts, and activities. The customer form displays contact and activity detail grids. Activity types are a lookup, and customer and contact references use locators. The sample also shows system forms, string resources, Config, and startup with sign-in.

## Run

From the CSharp directory, run:

```bash
dotnet run --project "Desktop Demos/05-mini-crm"
```

## First run

Choose **Yes** to set up a database and select a provider in **Database Connection**. SQLite is offered by default. Choose **No** or **Cancel** to exit. An existing database can be used if the selected provider does not support database creation through Tripous. Use a database dedicated to this sample.

The host applies the system and CRM schemas and adds example customers, contacts, activities and activity types. A new account table prompts for the first administrator’s credentials. On subsequent Release runs the login dialog is shown. In Debug, the sole active account can be selected automatically. Set `TRIPOUS_MINI_CRM_DEBUG_USER` to select a particular development account, or turn on **Use Users** in Config to exercise the login dialog.

Open **Customers**, select a sample customer and inspect its **Contact** and **Activity** detail grids. Open **Activities** to try the locator fields and the **Activity Type** lookup. Use **Application Settings** to change the default activity type or whether the customer list opens at startup.

## How startup fits together

`AppHost.Startup.cs` shows a maximized startup window while it checks connection settings and prepares the database. It applies the system and CRM schema domains, then calls `SampleData.Load`. The sample rows and installation marker are committed together so repeated launches preserve the existing records. The host then enables database logging, installs the localizer, scans types, and registers data descriptors before desktop forms. It registers commands for the signed-in session before showing the main window.

[Schema.sql](Data/Registry/Schema.sql) describes the application tables. [SchemaVersion1.cs](Data/Registry/SchemaVersion1.cs) registers one table per method in dependency order. The system tables are supplied by the shared System Schema.

## Follow the relationships

| Feature | Example |
| --- | --- |
| Master-detail | Customer owns Contact and Activity detail rows. The same Contact and Activity tables also have standalone modules and forms. |
| Lookup | Activity Type offers the small, seeded list of Call, Email, Meeting and Task. The stored value is the type ID. |
| Locator | Search for Customer by code or name and Contact by first or last name. A locator returns the referenced ID and can fill related display fields through the join mappings. |
| Code provider | The customer primary key is Id. The visible Code comes from the `CUSTOMER` series in `SYS_NUMBER_SERIES`. The example data reserves `C-0001` and `C-0002`, and the next sample customer starts at `C-0003`. |
| List filters | Customers can be filtered by code, name, city or active status. Contacts have customer, surname and primary-contact filters. Activities offer customer, contact, date, type and closed-status filters. |

In [RegistryVersion1.cs](Data/Registry/RegistryVersion1.cs), compare the locator result fields with the target `TableDef.AddJoin` definitions. The target reference field stores the selected ID. The projected joined fields supply names and codes to the locator editor. Follow the customer details from the customer module's table definition to the separate Contact and Activity list modules. [MiniCrmDataModule.cs](Data/DataModules/MiniCrmDataModule.cs) contains row defaults, including the configured activity type.

## Shell, settings and language

The sidebar shows System, Setup and CRM groups. The form pager hosts the data forms, and **Customer Modal** opens the customer form in a dialog. **Application Settings** opens `ConfigDialog`. The auto-open option applies after login, and the default activity type applies to new activities. **Change Password** is available for the signed-in user.

The toolbar saves the selected theme in the signed-in user’s settings. The System theme serves as a fallback, with Dark as the default. The sign-in culture comes from the user account.

On a fresh language catalog, the sample adds English and Greek and a translated Customers caption. Open **String Resources** to inspect the example. Sign in with the Greek culture to see the translated caption. The system log form displays messages written through the database log listener.

## Try it

1. Start with a fresh connection profile. Exercise **No** and **Cancel** before provisioning. Then accept the connection and create a test administrator.
2. Open a seeded customer and check its two detail grids. Add a disposable customer and confirm the generated code.
3. Add an activity, use the customer or contact locator, and select an activity type. Save, reopen and verify the references and details.
4. Try a list filter and **Customer Modal**. Update the default activity type in Config and check the next activity.
5. Restart using the saved connection. Verify that the sample rows appear only once, then test sign-in with login enabled.
