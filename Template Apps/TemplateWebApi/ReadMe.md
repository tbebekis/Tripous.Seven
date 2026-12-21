# TemplateWebApi

HTTPS host for RemoteDesktopTemplateApp and RemoteWebTemplateApp. The service uses [TemplateLib](../TemplateLib/ReadMe.md) for its application schema and data descriptors. It provides startup and login endpoints, server-side sessions, the authorized form registry and remote operations.

[AppHost.cs](AppHost.cs) initializes [Tripous.Logging](../../Tripous.Logging/ReadMe.md) and uses `FileLogListener`. The API does not register a database listener.

## Run locally

From the repository root with the .NET 10 SDK:

```bash
dotnet dev-certs https --trust
dotnet run --project "Template Apps/TemplateWebApi" --launch-profile TemplateWebApi
```

The development endpoint is `https://localhost:7643/`. Start a remote client and use its startup flow to prepare the database and create the first account. The development API can suggest a local SQLite database. To choose another database, configure `ConnectionStrings:TemplateApplication` on the API host and set `TemplateApplication:DbServerType` for providers other than SQLite. Outside Development, supply the database connection explicitly. For an empty account table, provide the initial account through the `TemplateApplication:Bootstrap` keys `UserName`, `FullName` and `Password`.

## Extend the API

- Add shared data modules and business rules in TemplateLib.
- Add the modules to publish in [RegistryOperations.cs](RemoteOperations/RegistryOperations.cs). The API filters the exported forms by the signed-in account's access.
- Register application operations in [AppHost.cs](AppHost.cs). Standard data entry uses the Tripous.RemoteOps handlers.
- When copying the template, use a unique cookie and application identity where applicable, database configuration name and Data Protection application name.

The browser client needs [TripousJS](../../Samples/MiniCrm/ReadMe.md#tripousjs). The API and remote desktop client build independently of that repository.
