# RemoteDesktopTemplateApp

Starter for an Avalonia desktop application that uses a Tripous Web API. It includes the startup window, login, a command sidebar, tabbed forms, toolbar, status bar, log and account theme selection.

## Run locally

Start a compatible API over trusted HTTPS. The suggested endpoint is the development [TemplateWebApi](../TemplateWebApi/ReadMe.md) at `https://localhost:7643/`.

```bash
dotnet run --project "Template Apps/RemoteDesktopTemplateApp"
```

Accept the suggested address or enter your own. The client remembers the address after sign-in. It displays the forms and commands from the signed-in user's API registry. The API owns the database connection, credentials and business rules.

## Add application features

[AppHost.cs](AppHost.cs) handles startup, login and local toolbar handlers. [RemoteFormDataModule.cs](RemoteFormDataModule.cs) adapts remote records to the desktop form runtime. [WebApiClient.cs](WebApiClient.cs) implements the HTTPS transport. The server must supply the startup and session endpoints, the `App.GetDesktopRegistry` packet and the operation handlers used by the available commands. Use TemplateWebApi as the contract example and add client-specific renderers where your application needs them.
