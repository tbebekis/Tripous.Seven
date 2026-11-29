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
