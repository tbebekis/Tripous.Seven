# MiniErp.WebApi

ASP.NET Core HTTPS host for the remote desktop and browser clients. It applies the ERP business rules from MiniErp.Lib to requests from signed-in sessions.

[MiniErp.RemoteOps](../MiniErp.RemoteOps/ReadMe.md) supplies the document, query and dashboard handlers shared with MiniErp.WebApp. [Program.cs](Program.cs) registers them alongside the API-specific operations.

## Configuration

The Development profile listens on `https://localhost:7543/`. Follow the [MiniErp setup guide](../ReadMe.md#remote-desktop-and-web) to trust the development certificate and choose a remote client.

Configure `ConnectionStrings:MiniErp` on this host when using your own database. Without a configured connection, the API offers a local SQLite path and saves the selected connection in its local application data folder. [Program.cs](Program.cs) owns host setup, while [ApiEndpoints.cs](ApiEndpoints.cs) maps the API.

## Setup status

Open the HTTPS root and follow [first installation](../ReadMe.md#first-installation).
Over loopback HTTPS, use MiniErp.RemApp to select a connection or
MiniErp.WebRemApp to confirm the suggested or configured database.
Create the first God account and verify sign-in before publishing the API.
The launch profile enables sample data through `MiniErp__LoadSampleData`.
Turn that setting off before using your own data.

For optional unattended installation, configure the connection and provide
`MiniErp__Bootstrap__UserName`, `MiniErp__Bootstrap__FullName` and
`MiniErp__Bootstrap__Password` securely on the host. Remove these settings
after the first account has been created.

Ordinary API requests return HTTP 503 until setup is complete. Clients can
still reach `/health/ready` and `/api/startup` to check the host and setup step.

## Run

From the repository root with the .NET 10 SDK:

```bash
dotnet run --project "Samples/MiniErp/MiniErp.WebApi" --launch-profile MiniErp.WebApi
```
