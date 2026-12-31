# MiniErp samples

MiniErp is a Tripous sample for sales, purchases, inventory, finance, accounting
and fixed assets. It has desktop and browser clients, each with a direct and
a remote version.

| Project | Role |
| --- | --- |
| [MiniErp.Common](MiniErp.Common/ReadMe.md) | Business types and rules shared by the hosts and clients. |
| [MiniErp.Lib](MiniErp.Lib/ReadMe.md) | Database schemas, sample data, data modules and business logic. |
| [MiniErp.RemoteOps](MiniErp.RemoteOps/ReadMe.md) | Shared document, query and dashboard handlers for WebApi and WebApp. |
| [MiniErp.Desktop](MiniErp.Desktop/ReadMe.md) | Avalonia forms and commands for the direct desktop app. |
| [MiniErp.App](MiniErp.App/ReadMe.md) | Avalonia desktop app with a direct database connection. |
| [MiniErp.WebApp](MiniErp.WebApp/ReadMe.md) | ASP.NET Core MVC app with a direct database connection and a TripousJS workspace. |
| [MiniErp.WebApi](MiniErp.WebApi/ReadMe.md) | HTTPS host for sign-in and remote data operations. Only the API host needs the database connection for the remote clients. |
| [MiniErp.RemApp](MiniErp.RemApp/ReadMe.md) | Avalonia desktop client that connects to MiniErp.WebApi. |
| [MiniErp.WebRemApp](MiniErp.WebRemApp/ReadMe.md) | ASP.NET Core MVC client that connects to MiniErp.WebApi and uses the WebApp workspace assets. |
| [MiniErp.Tests](MiniErp.Tests/ReadMe.md) | Tests for the schema and business workflows. |

## Shared session storage

All hosts use the same MiniErp database schema. Version 2 includes
`AppUserSession`, `DataProtectionKey` and the session indexes registered by
[SessionSchema](../Samples.SharedLib/SessionSchema.cs).
[Samples.SharedWebLib](../Samples.SharedWebLib) handles API sessions, key
storage and web setup. Desktop clients do not require ASP.NET Core.

Use a fresh sample database for this schema revision. A database already
marked version 2 without the session tables will skip their creation.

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
`MiniErp.WebApp` and `MiniErp.WebRemApp` reference the sibling
`TripousJS.Assets` project, which provides the JavaScript, CSS and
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

1. Run **MiniErp.App** for the desktop client, or run the **MiniErp.WebApp**
   launch profile and open `https://localhost:7550/` in a browser.
2. On the first run, follow the prompts to configure or prepare the database
   and create the first account. Load the sample data when prompted to try
   the demo workflows. Sign in with an existing account on later runs.

### First installation

Use the same steps in Development and Production. For a web installation,
keep the host private and open its HTTPS address directly on localhost.
For a Web API, run RemApp or WebRemApp on the API host. Confirm the
connection, create the first God account when prompted and verify sign-in
before enabling a reverse proxy or allowing external access. Once accounts
exist, startup offers sign-in. An unavailable administrator requires account
recovery. The first-run dialog does not reopen.

### Remote desktop and web

1. Run **MiniErp.WebApi**. Its Development launch profile listens at
   `https://localhost:7543/`. For a desktop-only run, **MiniErp Remote**
   starts both the API and **MiniErp.RemApp** in Rider. When no connection
   is configured, the API suggests a SQLite sample database
   in the API's local application data folder.
2. In **MiniErp.RemApp**, accept the suggested API address or enter your
   own. Confirm the database connection if prompted. Create the first account
   in **First Application Run**. The API loads the demo data and signs you
   in. The desktop client saves the address after the first successful
   sign-in in its per-user `connection.json`. Use **Change Server** at
   login or **System → Application Settings → Web API Address** to change it.
3. For the browser client, leave the API running, launch
   **MiniErp.WebRemApp**, and open `https://localhost:7552/`. Its
   `appsettings.json` sets `MiniErpApi:BaseUrl` to the development API.
   Update that key for a different endpoint. On a local API,
   the startup page can prepare the database and create the first account. If the API starts after
   the page opens, click **Try Again**.

Once signed in with the sample data loaded, open **Sales Orders** and use
the demonstration draft to try the order-to-receipt workflow.

## Regression tests

```bash
dotnet test Samples/MiniErp/MiniErp.Tests
```

The [test project](MiniErp.Tests/ReadMe.md) provisions its own databases.

## Produce the desktop demo packages

From the repository root on Linux, run:

```bash
./Scripts/publish-minierp-desktop.sh 7.26.1230.1
```

The script takes a release version in `7.YY.MMDD.N` format and an optional
second argument for the publish root. It needs the .NET 10 SDK, Git, Bash,
`tar`, `zip` and GNU core utilities. The default publish root is
`/home/teo/Dev/Tripous.Seven.Publish/`.

The versioned `desktop/MiniErp` directory contains the self-contained Linux
x64 and Windows x64 archives, `manifest.json` with the Git commit and the
checkout’s dirty status, and `SHA256SUMS`. Run `sha256sum -c SHA256SUMS`
in that directory to verify the artifacts. The script preserves any existing
release directory.

Each archive has a [visitor README](MiniErp.App/DesktopReleaseReadMe.md)
and an explicit desktop demo setting. MiniErp creates and seeds its SQLite
database in the user’s `Tripous.MiniErp.Demo` data folder before the first
sign-in. Later runs use that same database.
