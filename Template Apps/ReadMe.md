# Tripous application templates

The templates provide four .NET 10 clients, a common application data library and a Web API for the remote clients. Choose a direct or remote connection for each UI while keeping the application schema and business rules in one place.

| Project | Role |
| --- | --- |
| [TemplateLib](TemplateLib/ReadMe.md) | Shared schema, data descriptors, modules and business rules for the two direct hosts and the API. |
| [DesktopTemplateApp](DesktopTemplateApp/ReadMe.md) | Avalonia desktop host with a direct database connection. |
| [WebTemplateApp](WebTemplateApp/ReadMe.md) | ASP.NET Core MVC and TripousJS host with a direct database connection. |
| [TemplateWebApi](TemplateWebApi/ReadMe.md) | HTTPS host for sign-in, sessions, the authorized registry and remote data operations. |
| [RemoteDesktopTemplateApp](RemoteDesktopTemplateApp/ReadMe.md) | Avalonia client of TemplateWebApi. |
| [RemoteWebTemplateApp](RemoteWebTemplateApp/ReadMe.md) | ASP.NET Core MVC and TripousJS client of TemplateWebApi. |

Choose the logging destination in each host. DesktopTemplateApp references [Tripous.Data.Logging](../Tripous.Data.Logging/ReadMe.md) for database logging. TemplateWebApi references [Tripous.Logging](../Tripous.Logging/ReadMe.md) for file logging. TemplateLib needs neither reference.

## Run the starters

- **Direct desktop.** Run DesktopTemplateApp and follow its database and first-account setup.
- **Direct web.** Set up the [sibling TripousJS repository](../Samples/MiniCrm/ReadMe.md#tripousjs), start WebTemplateApp and open `https://localhost:7650/`.
- **Remote desktop.** Start TemplateWebApi at `https://localhost:7643/`, then start RemoteDesktopTemplateApp and accept that address.
- **Remote web.** Leave TemplateWebApi running, set up TripousJS, start RemoteWebTemplateApp and open `https://localhost:7652/`. Its settings point to the template API.

Follow the individual README for terminal commands, certificate setup and configuration. The remote clients receive descriptors and data over HTTPS. Configure the database on the API host for a remote deployment.

## Start a new application

Copy TemplateLib and the hosts you need. Include TemplateWebApi for a remote client. Update namespaces, project references, application identities and storage settings in the copy. Keep display-specific forms and shell commands in their hosts. Add tables, data descriptors and business rules in TemplateLib. The [RegBuilder guide](../Tools/RegBuilder/ReadMe.md) explains how to generate schema versions and descriptors from annotated SQL.
