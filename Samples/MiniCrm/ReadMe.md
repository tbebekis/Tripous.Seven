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
| [MiniCrm.RemClient](MiniCrm.RemClient/ReadMe.md) | Shared .NET HTTP client for the two remote clients, including token refresh and remote operations. |
| [MiniCrm.RemApp](MiniCrm.RemApp/ReadMe.md) | Avalonia desktop client that connects to MiniCrm.WebApi. |
| [MiniCrm.WebRemApp](MiniCrm.WebRemApp/ReadMe.md) | ASP.NET Core MVC client that connects to MiniCrm.WebApi and uses the WebApp workspace assets. |

## Shared session storage

All hosts use the same MiniCrm database schema. Version 1 includes
`AppUserSession`, `DataProtectionKey` and the session indexes registered by
[SessionSchema](../Samples.SharedLib/SessionSchema.cs).
[Samples.SharedWebLib](../Samples.SharedWebLib) handles API sessions, key
storage and web setup. Desktop clients do not require ASP.NET Core.

Use a fresh sample database for this schema revision. A database already
marked version 1 without the session tables will skip their creation.

## TripousJS

Clone [TripousJS](https://github.com/tbebekis/TripousJS) into the same
parent folder as `Tripous.Seven`. Run this from that parent folder:

```bash
git clone https://github.com/tbebekis/TripousJS.git
```

The two repositories should sit side by side:

```text
parent/
├── Tripous.Seven/
└── TripousJS/
```

TripousJS supplies the browser controls and data binding for the web
workspace, including editable grids, forms and dialogs. Both
`MiniCrm.WebApp` and `MiniCrm.WebRemApp` reference the sibling
`TripousJS.Assets` project, which provides the JavaScript, CSS, fonts and
images served under `/_content/TripousJS/`.

## Run the samples in development

1. Install the .NET 10 SDK and open `Tripous.Seven.slnx` in Rider.
2. For the browser clients, set up the [TripousJS](#tripousjs) sibling
   repository.
3. For HTTPS, run `dotnet dev-certs https --trust` once. The desktop client,
   browser and web host must trust the certificate used by the endpoint
   they connect to. On Linux, if the trust command reports that OpenSSL
   needs `SSL_CERT_DIR`, the shared desktop Rider configuration already
   includes the certificate directory. For a terminal launch, set it in
   that terminal:

   ```bash
   export SSL_CERT_DIR="$HOME/.aspnet/dev-certs/trust:/usr/lib/ssl/certs"
   ```

### Direct desktop and web

1. Run **MiniCrm.App** for the desktop client, or run the **MiniCrm.WebApp**
   launch profile and open `https://localhost:7450/` in a browser.
2. On the first run, follow the prompts to configure or prepare the
   database and create the first account. Sign in with an existing
   account on later runs.

### First installation

Use the same steps in Development and Production. For a web installation,
keep the host private and open its HTTPS address directly on localhost.
For a Web API, run RemApp or WebRemApp on the API host. Confirm the
connection, create the first God account when prompted and verify sign-in
before enabling a reverse proxy or allowing external access. Once accounts
exist, startup offers sign-in. An unavailable administrator requires account
recovery. The first-run dialog does not reopen.

### Remote desktop and web

1. Run **MiniCrm.WebApi**. Its Development launch profile listens at
   `https://localhost:7443/`. For a desktop-only run, **MiniCrm Remote**
   starts both the API and **MiniCrm.RemApp** in Rider.
2. In **MiniCrm.RemApp**, accept the suggested API address or enter your
   own. If the local API needs a database or its first
   account, follow the prompts. The desktop client saves the address
   after the first successful sign-in in its per-user `connection.json`.
   Use **Change Server** at login or **System → Application Settings →
   Web API Address** to change it.
3. For the browser client, leave the API running, launch
   **MiniCrm.WebRemApp**, and open `https://localhost:7452/`. Its
   `appsettings.json` sets `MiniCrmApi:BaseUrl` to the development API.
   Update that key for a different endpoint. On a local API,
   the startup page can also prepare the database and create the first
   account. If the API starts after the page opens, click **Try Again**.

Once signed in, open **Customers** and edit a contact to try the same
workflow in the direct and remote clients.

## Produce the desktop demo packages

From the repository root on Linux, run:

```bash
./Scripts/publish-minicrm-desktop.sh 26.12.10.1
```

The script takes a release version in `YY.MM.DD.N` format and an optional
second argument for the publish root. It needs the .NET 10 SDK, Git, Bash,
`tar`, `zip` and GNU core utilities. The default publish root is
`/home/teo/Dev/Tripous.Seven.Publish/`.

The versioned `desktop/MiniCrm` directory contains the self-contained Linux
x64 and Windows x64 archives, `manifest.json` with the Git commit and the
checkout’s dirty status, and `SHA256SUMS`. Run `sha256sum -c SHA256SUMS`
in that directory to verify the artifacts. The script preserves any existing
release directory.

Each archive has a [visitor README](MiniCrm.App/DesktopReleaseReadMe.md)
and an explicit desktop demo setting. On first run the demo creates and
seeds its own SQLite database in the user’s `Tripous.MiniCrm.Demo` data folder.
Later runs use that same database.
