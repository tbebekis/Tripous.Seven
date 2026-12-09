# MiniCrm.RemApp

Avalonia desktop client for MiniCrm.WebApi.

Start the API over HTTPS using its [README](../MiniCrm.WebApi/ReadMe.md).
Run `dotnet run` from this directory and sign in with an active MiniCrm
account. On first startup, accept the suggested API address
`https://localhost:7443/` or enter another HTTPS address. The client saves
the address in its local `connection.json` after sign-in. Use **Change
Server** at login or **Web API Address** under **Application Settings** to
change it. The client machine must trust the API certificate.

## Run both projects in Rider

Open `Tripous.Seven.slnx` and select the shared **MiniCrm Remote** compound
configuration. It starts the API on `https://localhost:7443` and the desktop
client waits up to ten seconds on each connection attempt before showing first-run setup or login.
If the API is unavailable, the address dialog lets you retry or change the address.
While waiting, the RemApp displays a connection status at the top of its window.
On first setup, the API profile suggests `MiniCrm.WebApi/bin/mini-crm-rider.db3`,
the SQLite file used by **MiniCrm.App (Shared Database)**, and installs the demo
data in the selected database.

With a local Development API, if the host needs a connection, RemApp opens
the desktop database connection dialog directly and sends the selection to
the API. If a connection is already configured and its database is missing,
RemApp asks before preparing it. The SQLite path is on
the API host. The host applies the schemas and saves the selected connection.

When the database has no users, RemApp opens the same First Run dialog as
MiniCrm.App. Enter the first account's details and RemApp signs in as that God
account immediately.

For optional automatic sign-in on later runs, set
`MiniCrm:Bootstrap:UserName` and `MiniCrm:Bootstrap:Password` in the Web API
project's local user secrets to match the account created above.
In Rider, the Debug RemApp uses the
local development credentials to sign in over HTTPS to the loopback API.
Keep the credentials in user secrets to use automatic sign-in. If the
credentials are unavailable or rejected, the normal login dialog opens.
Keep these values outside the shared run configurations.

On the development machine, run `dotnet dev-certs https --trust`. For automatic
sign-in, add the following keys to the Web API project's local user secrets
using the credentials of the account you created.

On Linux, if OpenSSL needs an explicit trust directory, set
`SSL_CERT_DIR` to `$HOME/.aspnet/dev-certs/trust:/usr/lib/ssl/certs` before
running the trust command. The shared RemApp Rider configuration passes the
same directories to the client.

```json
{
  "MiniCrm:Bootstrap:UserName": "demo-admin",
  "MiniCrm:Bootstrap:Password": "<password of the existing account>"
}
```

For a first check, sign in with that account, open **Acme Services**, edit a
phone number in **Contacts**, and save. Reopen the customer to confirm the
change was saved.

`MiniCrmApiClient` keeps the access and refresh tokens in memory and serializes
refresh calls. When the main window closes normally, the client gives the
API up to three seconds to revoke the session. If the API is unavailable,
the client still closes and the session expires on the server.
`DataModuleRemClient` sends list, edit and commit operations
using PascalCase JSON.

After sign-in, the sidebar builds navigation commands from the form definitions.
**CRM** contains **Customers**, **Contacts** and **Activities**, and **Setup**
contains **Activity Types** and **Number Series**. Choose **Customers** to open the shared
Customer form. The main toolbar toggles the sidebar and changes the theme. Open Find
to filter by code, name, city or active status, then use Refresh List to apply
the filters. Open a customer, edit a Contact in its detail grid and save.

The application host prepares the sidebar and toolbar commands before opening
the main window shared with `MiniCrm.App` in `MiniCrm.Desktop`. The remote form and its reference dialogs resolve definitions
through a finder for the signed-in session. Both desktop apps load that finder
from a PascalCase JSON packet. After login, the RemApp requests its packet
from the API using `App.GetDesktopRegistry`.

**Application Settings** opens the same dialog as the direct desktop app.
The Web API reads and saves the values in the MiniCrm database. When both apps
use the same database and account, they share the theme, customer-list startup
preference, and default activity type.

Use **General → Change Password** to change the password of the signed-in
account. For Rider automatic sign-in, update the password in local user secrets
after changing it.

The login dialog lists the active languages from the API. The client loads the
signed-in user's string resources in one API call.
Administrators can use **System → String Resources** to edit translations in
the same grid as the direct desktop app. The English source column is read-only.

Admins and God users can open **System → Application Users**. In the list,
choose **Home → Create User** to create an active standard account. Open an
existing profile and choose **Home → Change Password** to reset its password.
The **Log Sql** toolbar command toggles SQL statement logging on the API host.
The client log pane shows the current state and the SQL statements returned
for the client's subsequent operations. The responses include statement text
without parameter values.

To check that preferences follow the account in Rider, run the direct app with
**MiniCrm.App (Shared Database)**. This profile opens the same SQLite file as
**MiniCrm Remote**. The regular direct app profile uses its saved connection.
Use Insert and Save to create a customer with a server-generated code, or
select a customer in the list and confirm Delete to remove it. The API database
needs the `CUSTOMER` number series to generate codes.

In Activities, use Add to create a row with the API's default activity type,
date and open status. Select the activity type from the lookup list. In a Contact
name cell, type a search term followed by `?` to look up a contact through
the API. Save the Customer to persist the activity changes.

Insert and Add use `DataModule.GetRowDefaults`. For a detail row, the request
sends the current working tree and the selected parent ID, including any
unsaved changes. The server returns the prepared row and Save persists it.

Use Show List, Edit and Add in the Activity Type context menu to open the
remote Activity Types form. After editing or adding a type, Save, return to
the list and choose OK to apply the result. Reload refreshes the lookup from
the API. The Contact reference menu also supports Show List, Edit and Add.
In the Contact form, search for a Customer by code or name followed by `?`.
Use Clear in a Contact reference cell to remove the association.

Open the FactBox pane on a saved Customer to see the Structure tab. The
client retrieves its data from `DataModule.GetFactBoxes` through the API.

## Terminal launch

From the repository root with the .NET 10 SDK:

```bash
dotnet run --project "Samples/MiniCrm/MiniCrm.RemApp"
```

Start the [API](../MiniCrm.WebApi/ReadMe.md#run-locally) first. See the [shared HTTP client](../MiniCrm.RemClient/ReadMe.md) when tracing requests from the desktop host.
