# MiniCrm.RemApp

Avalonia desktop client for MiniCrm.WebApi.

Start the API over HTTPS using its [README](../MiniCrm.WebApi/ReadMe.md).
Run `dotnet run` from this directory and sign in with an active MiniCrm
account. The client defaults to `https://localhost:7443/`. Set
`MINICRM_API_URL` to use another HTTPS address. The API certificate must be
trusted by the machine running the client.

## Run both projects in Rider

Open `Tripous.Seven.slnx` and select the shared **MiniCrm Remote** compound
configuration. It starts the API on `https://localhost:7443` and the desktop
client waits up to one minute for the API startup probe before showing login.
The API profile uses its own SQLite database under `MiniCrm.WebApi/bin`
and installs the demo data.

Before the first run, trust the .NET development HTTPS certificate and set
`MiniCrm:Bootstrap:UserName`, `MiniCrm:Bootstrap:FullName` and
`MiniCrm:Bootstrap:Password` in the Web API project's local user secrets.
The API creates the first account once. Remove the bootstrap secrets after
the account is created. Keep these values outside the shared run configurations.

On the development machine, run `dotnet dev-certs https --trust`. Add the
following keys to the Web API project's local user secrets and replace the
example values before running the compound configuration.

```json
{
  "MiniCrm:Bootstrap:UserName": "demo-admin",
  "MiniCrm:Bootstrap:FullName": "Demo Administrator",
  "MiniCrm:Bootstrap:Password": "<choose a password>"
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

After sign-in, the shared Customer form opens with the default list. Open Find
to filter by code, name, city or active status, then use Refresh List to apply
the filters. Open a customer, edit a Contact in its detail grid and save.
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
