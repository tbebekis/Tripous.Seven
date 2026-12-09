# Tripous.Web

ASP.NET Core helpers and WebDesk infrastructure for Tripous browser applications.

## Code tour

[WebDesk](WebDesk/) provides the form registry, form providers and workspace descriptors. [WebController.cs](WebController.cs) exposes controller helpers. A consuming host supplies its own session, data source, Razor views and JavaScript assets. See [MiniCrm.WebApp](../Samples/MiniCrm/MiniCrm.WebApp/ReadMe.md) for a direct host and [MiniCrm.WebRemApp](../Samples/MiniCrm/MiniCrm.WebRemApp/ReadMe.md) for an API-backed host.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous.Web"
```
