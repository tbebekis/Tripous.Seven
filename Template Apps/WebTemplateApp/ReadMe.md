# WebTemplateApp

Starter for a direct ASP.NET Core MVC application using WebDesk, TripousJS and a database connection on the web host. It includes a startup page, session authentication, workspace, themes and standard system forms.

## Run locally

Install the .NET 10 SDK, set up the [sibling TripousJS repository](../../Samples/MiniCrm/ReadMe.md#tripousjs), and trust the ASP.NET Core development certificate. From the repository root:

```bash
dotnet dev-certs https --trust
dotnet run --project "Template Apps/WebTemplateApp" --launch-profile WebTemplateApp
```

Open `https://localhost:7650/`. On a fresh local development instance, follow the database and first-account setup prompts. To supply an existing database, configure `ConnectionStrings:WebTemplateApp` and set `WebTemplateApp:DbServerType` when using a provider other than SQLite. For an empty account table outside Development, supply the initial account through the `WebTemplateApp:Bootstrap` configuration keys `UserName`, `FullName` and `Password`.

## Add application features

- Add the application schema, modules, lookups and locators in [TemplateLib](../TemplateLib/ReadMe.md). The host applies the shared schema after the System Schema.
- In [AppHost.cs](AppHost.cs), add WebDesk form definitions for those modules and register any custom Ajax operations.
- In [TemplateCommands.cs](../TemplateLib/TemplateCommands.cs), add workspace commands. Extend [AppSettings.cs](../TemplateLib/AppSettings.cs) for application settings.
- Give the copy a unique project name, namespace, session cookie and database settings key. Update its launch profile and project references.

The [RegBuilder guide](../../Tools/RegBuilder/ReadMe.md) shows how to generate schema versions, data descriptors and WebDesk registrations from annotated SQL.
