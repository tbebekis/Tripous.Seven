# MiniCrm.WebRemApp

MiniCrm.WebRemApp is the browser client for MiniCrm.WebApi. It uses the
WebDesk workspace and TripousJS assets shared with MiniCrm.WebApp. It has
no database connection and shares the HTTP client in `MiniCrm.RemClient` with
MiniCrm.RemApp.

## Run locally

1. Start MiniCrm.WebApi with a prepared database and an active account.
2. Run the MiniCrm.WebRemApp profile and open `https://localhost:7452/`.
3. Sign in, open **CRM → Customers**, edit a customer and save a change
   to one of its contacts.

The remote client defaults to `https://localhost:7443/` for the API.
Set `MiniCrmApi:BaseUrl` in `appsettings.json` to use another HTTPS address. The WebRemApp host
must trust the API's TLS certificate.

API credentials are held in memory on the WebRemApp server. The browser
receives a secure authentication cookie containing the local session
identifier. Restarting WebRemApp requires users to sign in again.

The workspace includes the CRM, System and Setup forms, along with
Application Settings, Change Password, Connection Info and String Resources.
The WebApi supplies data, account operations and the authorized commands.

For local Development over loopback HTTPS, WebRemApp can confirm the
API's configured database or its suggested SQLite database, then create the
first God account. To use a different connection, configure it on the API
host before starting the browser. Production provisioning is a follow-up.

## Terminal launch

From the repository root with the .NET 10 SDK:

```bash
dotnet run --project "Samples/MiniCrm/MiniCrm.WebRemApp" --launch-profile MiniCrm.WebRemApp
```

Set up the [sibling TripousJS repository](../ReadMe.md#tripousjs) and start the [API](../MiniCrm.WebApi/ReadMe.md#run-locally) before launching this host.
