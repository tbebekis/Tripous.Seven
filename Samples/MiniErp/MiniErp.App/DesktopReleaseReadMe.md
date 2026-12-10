# MiniErp desktop demo

MiniErp is a Tripous sample for exploring sales, purchases, inventory and accounting workflows.
Extract the entire archive to a folder of your choice. Keep the executable and
the other extracted files together.

- **Linux x64:** Extract the `.tar.gz` with an archive tool that preserves
  executable permissions, or with `tar -xzf <archive>`. Run `./MiniErp.App`
  from the extracted folder.
- **Windows x64:** Extract the `.zip` and open `MiniErp.App.exe`.

On first launch, MiniErp creates a local SQLite database and loads sample
records, including a draft sales order. Sign in with user name **admin** and password **tripous**. Change
the password from **General → Change Password**. The account has full
administrator access.

## Data, settings and logs

- **Linux:** `$XDG_CONFIG_HOME/Tripous.MiniErp.Demo/` when `XDG_CONFIG_HOME`
  is set, or `~/.config/Tripous.MiniErp.Demo/` by default.
- **Windows:** `%APPDATA%\Tripous.MiniErp.Demo\`.

The database is `mini-erp.db3`. User preferences and the application log are
stored in that database. Use the log panel to view the current session’s log.
Filesystem logs, if enabled, use the `Logs` subfolder by default.
`desktop-demo.json` belongs next to the executable and enables first-run
demo setup.

## Update

Close MiniErp. Extract the new release into a new folder and run it from
there. Keep the data folder above. The new release opens the same database
and retains your records, settings and password. To back up the demo,
copy the data folder while MiniErp is closed.

## Requirements

Use a 64-bit graphical desktop on Linux or Windows. The package includes
the .NET runtime and the native SQLite binaries. Linux still needs the
native libraries used by .NET and Avalonia, including glibc, ICU, OpenSSL,
X11 (or XWayland), fontconfig, and the system graphics libraries. On
Windows, use a Windows version supported by .NET 10 with a graphical
desktop and the system graphics libraries available.
