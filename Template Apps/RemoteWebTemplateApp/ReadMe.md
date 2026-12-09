# RemoteWebTemplateApp

Starter for an ASP.NET Core MVC browser application backed by a Tripous Web API. The web host renders the workspace and holds the API session server-side. The API owns the application database and business rules.

## Run locally

Install the .NET 10 SDK, set up the [sibling TripousJS repository](../../Samples/MiniCrm/ReadMe.md#tripousjs), and start a compatible API over trusted HTTPS. The [TemplateWebApi](../TemplateWebApi/ReadMe.md) at `https://localhost:7643/` is the development example. Set `RemoteApi:BaseUrl` in [appsettings.json](appsettings.json) to select a different endpoint.

```bash
dotnet run --project "Template Apps/RemoteWebTemplateApp" --launch-profile RemoteWebTemplateApp
```

Open `https://localhost:7652/` and sign in. The web host must trust the API certificate. In local Development, the startup page offers the first-run actions advertised by the API.

## Add application features

[RemoteWorkspaceOperations.cs](AjaxOperations/RemoteWorkspaceOperations.cs) converts the authorized API registry into WebDesk forms. [RemoteDataOperations.cs](AjaxOperations/RemoteDataOperations.cs) forwards form requests. [HomeController.cs](Controllers/HomeController.cs) handles the browser startup and session flow. The API must provide the startup and session endpoints, `App.GetDesktopRegistry` and the operations exposed to its clients. Use TemplateWebApi as the contract example and extend the form mapping for application-specific views or JavaScript classes.
