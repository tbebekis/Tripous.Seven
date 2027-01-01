# MiniErp.WebRemApp

Remote ASP.NET Core MVC browser host for MiniErp. It renders the WebDesk workspace and calls MiniErp.WebApi for data and business operations.

The [workspace translations](../MiniErp.WebApp/ReadMe.md#workspace-translations) come from the API database for the current session.

## Local setup

Follow the [TripousJS setup](../ReadMe.md#tripousjs), start [MiniErp.WebApi](../MiniErp.WebApi/ReadMe.md), then start this host and open `https://localhost:7552/`. [appsettings.json](appsettings.json) sets `MiniErpApi:BaseUrl`. The browser host must trust the API certificate. The API owns the ERP database and the sign-in flow.

On the API host, confirm the suggested or configured database and create the first God account when prompted. Verify sign-in before allowing external access.

## Run

From the repository root with the .NET 10 SDK:

```bash
dotnet run --project "Samples/MiniErp/MiniErp.WebRemApp" --launch-profile MiniErp.WebRemApp
```
