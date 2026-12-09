# TemplateLib

Application data library shared by DesktopTemplateApp, WebTemplateApp and TemplateWebApi. The two remote clients use these definitions through the API.

- [Registry/Schema.sql](Registry/Schema.sql) and [Registry/SchemaVersion1.cs](Registry/SchemaVersion1.cs) are the starting point for application tables.
- [Registry/Registry.cs](Registry/Registry.cs) registers the schema and runtime descriptors. Add application modules, lookups, locators and business rules here and in the application data modules.
- [AppSettings.cs](AppSettings.cs) and [TemplateCommands.cs](TemplateCommands.cs) provide settings and command definitions used by the browser host and API.

The application schema is shared across the direct and remote deployment models. The API applies its own session storage after the shared schema. See the [templates overview](../ReadMe.md) for the project layout and the [RegBuilder guide](../../Tools/RegBuilder/ReadMe.md) for generating descriptors.
