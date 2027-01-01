# MiniErp.WebApp

Direct ASP.NET Core MVC browser host for MiniErp. The web host connects to the database and uses the common ERP modules.

[AppHost.cs](AppHost.cs) registers the [MiniErp.RemoteOps](../MiniErp.RemoteOps/ReadMe.md) handlers shared with MiniErp.WebApi. The browser host checks form access and renders query results locally.

## Local setup

Complete [first installation](../ReadMe.md#first-installation) over local HTTPS before publishing the application.

Set up the [sibling TripousJS repository](../ReadMe.md#tripousjs) and HTTPS per the [MiniErp guide](../ReadMe.md#run-the-samples-in-development). Open `https://localhost:7550/` and follow first-run setup to prepare the database and create an account. [AppHost.cs](AppHost.cs) registers the WebDesk forms and commands. The project includes the workspace views and assets also used by the remote browser host.

## Run

From the repository root with the .NET 10 SDK:

```bash
dotnet run --project "Samples/MiniErp/MiniErp.WebApp" --launch-profile MiniErp.WebApp
```

## Workspace translations

Sign in with an active language. The workspace loads its captions from the authenticated session on each page load. Administrators can edit **String Resources** and reload the page to see changes. Missing translations fall back to English. The language choice at sign-in takes precedence over the profile for that session.

Fresh MiniErp sample databases include 357 English and Greek resource pairs, covering all 72 data form titles, command groups, views, accessibility labels and SQL logging messages. Existing databases keep their translations. Reopening the application does not reapply the sample data.

Both web hosts use single spaces in generated titles and recognize `Salespeople` as plural. If a form has only an English fallback, the workspace also checks for a translation saved with doubled spaces or the old `Salespeoples` spelling. A translation under the corrected key takes precedence.

To test, translate the `About` key, sign in with that language and check the toolbar tooltip and dialog title.

## Public web demo

The standard sample starts with `PublicDemo:Enabled` disabled. To build the
public demo for Linux x64, run the following command from the repository root
with the desired release version:

```bash
./Scripts/publish-minierp-web-demo.sh 7.26.1230.1
```

The versioned output goes to
`/home/teo/Dev/Tripous.Seven.Publish/<version>/web/MiniErp/`. An optional
second argument overrides the publish root. The archive includes the browser
assets, a checked SQLite snapshot built from the current schema and sample
data, and the [deployment instructions](../../../Scripts/PublicDemo/MiniErp/README.md).
The MiniErp service uses port 7420 on IPv4 loopback and its own database.

For the coordinated release of both desktop and both web demos, run
`./Scripts/publish-demo-release.sh`. It reads the shared version from
`Directory.Build.props` and stages the full release before making it available
under the versioned output directory.
