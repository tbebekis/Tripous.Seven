# MiniErp.RemApp

Avalonia desktop client for MiniErp.WebApi. The API's development launch
profile listens at `https://localhost:7543/`.

In Rider, run **MiniErp Remote** to start the API and desktop client
together. On the API host, choose a connection or confirm the suggested
SQLite database. Create the first God account when prompted. The launch
profile enables demo data. Verify sign-in before allowing external access.

The client must trust the API's HTTPS certificate. For the .NET development certificate, run
`dotnet dev-certs https --trust` if it is not already trusted.

On first startup, accept the suggested API address or enter a different
HTTPS address. The client stores the address in `connection.json` in its
per-user settings folder after signing in. Use **Change Server** at login
or **System → Application Settings → Web API Address** to change it.
A change made in Application Settings takes effect at the next startup.

## Terminal launch

From the repository root with the .NET 10 SDK:

```bash
dotnet run --project "Samples/MiniErp/MiniErp.RemApp"
```

Start [MiniErp.WebApi](../MiniErp.WebApi/ReadMe.md) first. See the [sample guide](../ReadMe.md#remote-desktop-and-web) for HTTPS trust and the remote browser alternative.
