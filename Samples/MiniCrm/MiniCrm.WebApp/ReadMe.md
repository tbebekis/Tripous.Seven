# MiniCrm.WebApp

ASP.NET Core MVC host for the direct MiniCrm web sample. It references
`MiniCrm.Lib` for the application data layer and the sibling
`TripousJS/TripousJS.Assets` project for its browser assets.

## Startup page

The browser opens `Home/Startup` through the default route. This dedicated
page is the web equivalent of the desktop `StartupMainWindow`. It presents
the application title and startup status, and opens TripousJS dialogs for
Database Connection, First Application Run and Login. [MiniCrm.WebRemApp](../MiniCrm.WebRemApp/ReadMe.md) uses the same startup convention for the remote browser workflow.

The web host and desktop clients use the same `StartupInfo` contract.
`GET /Home/GetStartupInfo` returns the next startup step as PascalCase JSON.

Open `Tripous.Seven.slnx` in Rider and run the `MiniCrm.WebApp` launch profile.
Keep the `TripousJS` and `Tripous.Seven` repositories as sibling directories.
The Razor layout loads the shared scripts and styles from
`/_content/TripousJS/`.

## Database

Complete [first installation](../ReadMe.md#first-installation) over local HTTPS before publishing the application.

The host opens the configured database and applies the System and MiniCrm
schemas. On local HTTPS, when the database is missing and the
provider supports creating it, the startup page opens **Database Connection**.
If no connection is configured, **Properties** shows the fields supported by
the selected provider and **Connection String** shows a read-only preview with
the password masked. **Test Connection** runs on the host and leaves a missing
database untouched. **OK** prepares the database and schemas while the startup
page shows progress. The host saves a newly selected connection under its
`bin` directory after preparation succeeds.

The Rider profile suggests `[Data]/mini-crm-webapp.db3` and enables sample
data. The SQLite provider resolves `[Data]` to the host application data folder. To use an
existing database, set `ConnectionStrings__MiniCrm`. For a provider other
than SQLite, also set `MiniCrm__DbServerType`. Set `MiniCrm__LoadSampleData=false` when running
the Rider profile against an existing installation where demo data is unwanted.

## Sign in

Open `https://localhost:7450/` with the Rider profile. In a new installation,
accept the **Database Connection** dialog, then create the first God account when prompted.
Once the database has accounts, the startup page displays the login form.

For optional unattended installation, configure the connection and provide
these settings securely on the host.

- `MiniCrm:Bootstrap:UserName`
- `MiniCrm:Bootstrap:FullName`
- `MiniCrm:Bootstrap:Password`

Startup creates the first God account when the account table is empty. Remove the
bootstrap values after provisioning.

The startup page signs the browser in with an HTTPS-only authentication cookie.
The host reads the current active profile from the database for each
authenticated request. The signed-in page shows the account and role and
provides a logout button.

## Customers

The **Commands** sidebar lists the forms returned by `App.GetWebForms`.
Under **CRM**, open **Customers** or **Contacts** in a workspace tab. Both
use `tp.WebDataForm`. In Customers, select a customer and choose **Edit**. Change a phone number in the Contacts
detail grid and choose **Save** or press **Ctrl+S**. The browser sends the
item tree to the existing Customer data module through the authenticated
MVC Ajax endpoint.

The shared `WebDeskAjaxController` receives browser requests at
`POST /Ajax/Execute`. The MiniCrm controller supplies the authenticated
`UserContext`. At startup, `AppHost` registers classes marked with
`AjaxOperationAttribute` from the framework and application assemblies.
The framework's `App.GetWebForm` renders a registered form, and its data
operations call the existing RemoteOps.

## Terminal launch

From the repository root with the .NET 10 SDK:

```bash
dotnet run --project "Samples/MiniCrm/MiniCrm.WebApp" --launch-profile MiniCrm.WebApp
```

Follow [TripousJS setup](../ReadMe.md#tripousjs), then open `https://localhost:7450/`.

## Workspace translations

Sign in with an active language. The workspace loads its captions from the authenticated session on each page load. Administrators can edit **String Resources** and reload the page to see changes. Missing translations fall back to English. The language choice at sign-in takes precedence over the profile for that session.

Fresh sample databases include English and Greek examples. Existing databases keep their translations. To test, translate the `About` key, sign in with that language and check the toolbar tooltip and dialog title.

## Public web demo

The standard sample starts with `PublicDemo:Enabled` disabled. To build the
public demo for Linux x64, run the following command from the repository root
with the desired release version:

```bash
./Scripts/publish-minicrm-web-demo.sh 7.26.1230.1
```

The versioned output goes to
`/home/teo/Dev/Tripous.Seven.Publish/<version>/web/MiniCrm/`. An optional
second argument overrides the publish root. The script builds the app and
its browser assets, creates a fresh SQLite snapshot from the current schema
and sample data, and records the Tripous.Seven and TripousJS revisions.

The archive contains the [deployment instructions](../../../Scripts/PublicDemo/MiniCrm/README.md)
and examples for systemd and Caddy. Enable public demo mode only with the
packaged snapshot and the external Production configuration. The public
site uses one limited account. Restarting the instance invalidates its
browser sessions.
