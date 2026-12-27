# MiniCrm.WebApi

ASP.NET Core service for the remote MiniCrm clients. It uses `MiniCrm.Lib`
for shared definitions and `Tripous.RemoteOps` to dispatch operations with
a server-created `UserContext`.

[AppHost.cs](AppHost.cs) initializes [Tripous.Logging](../../../Tripous.Logging/ReadMe.md) and uses `FileLogListener`. The API does not register a database listener.

## Run locally

Complete [first installation](../ReadMe.md#first-installation) and verify sign-in before publishing the API.

Open [the API home page](https://localhost:7443/) with the development profile.
The HTTPS root shows the next setup step or `Ready`. With a missing connection
or an empty account table, ordinary API requests return HTTP 503. The startup
routes remain available under their existing access rules. The clients use
`/health/ready` to detect the running host even during setup.

Set `ConnectionStrings__MiniCrm` to a connection string and
`MiniCrm__DbServerType` to the Tripous provider name if using a provider other
than SQLite. For SQLite, an example value is
`Data Source=/path/to/mini-crm.db3;Foreign Keys=True`. Startup applies the system
and MiniCrm schemas.

For a fresh demo database, set `MiniCrm__LoadSampleData=true` to install the
sample records and the `CUSTOMER` number series used to generate customer codes.
For a database containing your own data, provision that number series in the
desktop Number Series form.

For optional unattended installation, supply `MiniCrm__Bootstrap__UserName`,
`MiniCrm__Bootstrap__FullName`, and `MiniCrm__Bootstrap__Password` through local
configuration or a secret store. Startup creates the first account as God. Remove
the bootstrap credentials from configuration after provisioning. On an existing
database, sign in with an existing active account.

Over loopback HTTPS, RemApp or WebRemApp guides the installer
through database setup and first-account creation. If no connection is
configured, RemApp sends the selected connection to the API. The API prepares
the database and persists the connection under the host's `bin` directory.
Startup advertises the available setup steps. The first-account request issues
the God account's session after creation.

Configure an HTTPS endpoint in Kestrel. For local development with a trusted ASP.NET
Core development certificate, run the named profile from the repository root:

```bash
dotnet run --project "Samples/MiniCrm/MiniCrm.WebApi" --launch-profile MiniCrm.WebApi
```

## API

| Method and path | Request | Result |
| --- | --- | --- |
| GET `/api/login/cultures` | HTTPS | Active login cultures, with the default first |
| GET `/api/startup` | HTTPS and optional bearer access token | `StartupInfo` with the next step and login cultures when required |
| POST `/api/startup/database` | Loopback HTTPS, optional JSON `ServerType` and `ConnectionString` when a connection is already configured | HTTP 204 after preparing the database |
| POST `/api/startup/first-account` | Loopback HTTPS, JSON with `UserName`, `FullName` and `Password` | Token pair for the first God account, or HTTP 409 if an account already exists |
| POST `/api/login` | JSON with `UserName`, `Password` and optional `CultureCode` | `AccessToken`, `RefreshToken`, and `ExpiresIn` in seconds |
| POST `/api/refresh` | JSON with the current `RefreshToken` | A new token pair and expiry |
| POST `/api/operations` | Bearer access token and a JSON `RemoteRequest` | `RemoteResponse` |
| POST `/api/logout` | Bearer access token | 204 and revocation of the current session |

The access token lives for up to 15 minutes and the session expires eight hours
after login. Keep the tokens in memory on the desktop client. Serialize refresh
calls and replace the pair after a successful refresh. Reusing a still valid
refresh token that has already been consumed revokes the session. If the refresh
response is lost after the database update, sign in again.

Send these authenticated password operations to `POST /api/operations`.
The request uses the standard GUID `Id`, `OperationName`, and `Params`.

| Operation | Parameters |
| --- | --- |
| `AppUser.ChangePassword` | `CurrentPassword`, `NewPassword`. The account comes from the session. |
| `AppUser.ResetPassword` | `UserId`, `NewPassword`. Requires Admin or God. Resetting a God account requires God. |
| `AppUser.Create` | `UserName`, `FullName`, `Password`. Requires Admin or God and creates an active standard user. |

A personal password change retains the calling API session and revokes the
account's other sessions. A password reset revokes every session for the
target account. A personal change in the direct desktop app revokes every API
session for the account because it has no calling API session. Revocation
commits with the password change.

The API checks session validity on every protected request. Once an hour, its
background worker deletes expired and revoked sessions in batches of 100.

The desktop client loads the authorized form descriptors with
`App.GetDesktopRegistry` and the effective language dictionary with
`App.GetStringResources`. `Settings.Load` and `Settings.Save` share account
preferences with the direct desktop app. Admins and God users can manage
translations through `App.ResourceTranslations.Load`, `.Save`, and `.Delete`.

`App.ToggleLogSql` toggles statement logging on the API host. While enabled,
an Admin or God can set `IncludeSqlLog` to true in an operation's `Params`.
The response includes captured `SqlStatements` for that request without
parameter values.

## Production deployment

- Configure HTTPS to the API. Behind a load balancer, use TLS passthrough or
  re-encrypt to Kestrel. The sample requires HTTPS as observed by the API.
- Configure all instances of one deployment to use the same database for
  sessions and the Data Protection key ring. The app uses `MiniCrm.WebApi` as
  its Data Protection application name. Give separate deployments separate
  key stores. Apply schema changes from one instance before starting the rest.
- Encrypt the persisted key ring with a certificate. Configure
  `MiniCrm__KeyCertificatePath` with the path to a PKCS#12 file and supply
  `MiniCrm__KeyCertificatePassword` through secret configuration. Make the
  same private key available to the API service accounts and manage it
  separately from the database. Configure the certificate before first use.
  When rotating it, configure Data Protection to decrypt with the previous
  certificate for as long as stored keys encrypted with it are needed.
- Keep request bodies for login and refresh, Authorization headers, and token
  responses out of application and proxy logs. Apply rate limits at the API
  gateway or reverse proxy, especially for sign-in and refresh.
