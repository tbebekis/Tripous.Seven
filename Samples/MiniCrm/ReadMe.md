# MiniCrm samples

MiniCrm is a Tripous sample for working with customers, contacts and activities.
It has desktop and browser clients, each with a direct and a remote version.

| Project | Role |
| --- | --- |
| [MiniCrm.Lib](MiniCrm.Lib/ReadMe.md) | Database schema, sample data, data modules and common application settings and commands. |
| [MiniCrm.Desktop](MiniCrm.Desktop/ReadMe.md) | Shared Avalonia windows and forms for both desktop clients. |
| [MiniCrm.App](MiniCrm.App/ReadMe.md) | Avalonia desktop app with a direct database connection. |
| [MiniCrm.WebApp](MiniCrm.WebApp/ReadMe.md) | ASP.NET Core MVC app with a direct database connection and a TripousJS workspace. |
| [MiniCrm.WebApi](MiniCrm.WebApi/ReadMe.md) | HTTPS host for sign-in and remote data operations. Only the API host needs the database connection for the remote clients. |
| MiniCrm.RemClient | Shared .NET HTTP client for the two remote clients, including token refresh and remote operations. |
| [MiniCrm.RemApp](MiniCrm.RemApp/ReadMe.md) | Avalonia desktop client that connects to MiniCrm.WebApi. |
| [MiniCrm.WebRemApp](MiniCrm.WebRemApp/ReadMe.md) | ASP.NET Core MVC client that connects to MiniCrm.WebApi and uses the WebApp workspace assets. |

## Direct clients

Open `Tripous.Seven.slnx` in Rider. Run **MiniCrm.App** by itself for the
desktop version, or run the **MiniCrm.WebApp** launch profile and open
`https://localhost:7450/` for the browser version. Follow the first-run
prompts to prepare a database and create the first account.

## Remote clients

1. Run **MiniCrm.WebApi** first. The shared Rider configuration serves
   `https://localhost:7443/` in Development.
2. Run **MiniCrm.RemApp** for the desktop version. The **MiniCrm Remote**
   compound configuration can start the API and desktop client together.
   For a fresh local Development API, RemApp offers database setup
   and creation of the first account.
3. For the browser version, leave the API running and launch
   **MiniCrm.WebRemApp**, then open `https://localhost:7452/`. If the API
   becomes available after the startup page opens, click **Try Again**.
   WebRemApp can also prepare the configured or suggested database and
   first account on a local Development API. RemApp offers **Try Again**
   and **Exit** if it cannot connect.

Both remote clients default to `https://localhost:7443/`. Set
`MINICRM_API_URL` to connect to another HTTPS API address. The client
machine or WebRemApp host must trust the API's HTTPS certificate.

The browser projects expect the **TripousJS** repository next to
**Tripous.Seven**. Once signed in, open **Customers** and edit a contact
to try the same workflow in the direct and remote clients.
