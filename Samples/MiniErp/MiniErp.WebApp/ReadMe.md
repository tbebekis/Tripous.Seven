# MiniErp.WebApp

Direct ASP.NET Core MVC browser host for MiniErp. The web host connects to the database and uses the common ERP modules.

## Local setup

Set up the [sibling TripousJS repository](../ReadMe.md#tripousjs) and HTTPS per the [MiniErp guide](../ReadMe.md#run-the-samples-in-development). Open `https://localhost:7550/` and follow first-run setup to prepare the database and create an account. [AppHost.cs](AppHost.cs) registers the WebDesk forms and commands. The project includes the workspace views and assets also used by the remote browser host.

## Run

From the repository root with the .NET 10 SDK:

```bash
dotnet run --project "Samples/MiniErp/MiniErp.WebApp" --launch-profile MiniErp.WebApp
```
