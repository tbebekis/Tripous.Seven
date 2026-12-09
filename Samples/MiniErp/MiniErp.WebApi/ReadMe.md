# MiniErp.WebApi

ASP.NET Core HTTPS host for the remote desktop and browser clients. It applies the ERP business rules from MiniErp.Lib to requests from signed-in sessions.

## Configuration

The Development profile listens on `https://localhost:7543/`. Follow the [MiniErp setup guide](../ReadMe.md#remote-desktop-and-web) to trust the development certificate and choose a remote client.

Configure `ConnectionStrings:MiniErp` on this host when using your own database. The sample Development profile can prepare a local SQLite database when the connection string is omitted. [Program.cs](Program.cs) owns host setup, while [ApiEndpoints.cs](ApiEndpoints.cs) maps the API.

## Run

From the repository root with the .NET 10 SDK:

```bash
dotnet run --project "Samples/MiniErp/MiniErp.WebApi" --launch-profile MiniErp.WebApi
```
