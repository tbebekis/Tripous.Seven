# MiniErp.WebApi

ASP.NET Core HTTPS host for the remote desktop and browser clients. It applies the ERP business rules from MiniErp.Lib to requests from signed-in sessions.

## Configuration

The Development profile listens on `https://localhost:7543/`. Follow the [MiniErp setup guide](../ReadMe.md#remote-desktop-and-web) to trust the development certificate and choose a remote client.

Configure `ConnectionStrings:MiniErp` on this host when using your own database. The sample Development profile can prepare a local SQLite database when the connection string is omitted. [Program.cs](Program.cs) owns host setup, while [ApiEndpoints.cs](ApiEndpoints.cs) maps the API.

## Setup status

Open the HTTPS root to check the next setup step. Without a configured connection
or local sample database, set `ConnectionStrings__MiniErp` and restart the API.
For an empty account table, set `MiniErp__Bootstrap__UserName`,
`MiniErp__Bootstrap__FullName` and `MiniErp__Bootstrap__Password` securely on
the host. Restart the API to create the first administrator. Once the page
shows `Ready`, remove these settings and restart. For the local Development
sample, MiniErp.RemApp can create the first account over loopback HTTPS.

Ordinary API requests return HTTP 503 until setup is complete. Clients can
still reach `/health/ready` and `/api/startup` to check the host and setup step.

## Run

From the repository root with the .NET 10 SDK:

```bash
dotnet run --project "Samples/MiniErp/MiniErp.WebApi" --launch-profile MiniErp.WebApi
```
