# MiniCrm.RemClient

Shared HTTP client for the MiniCrm desktop and browser remote hosts.

## Integration

[WebApiClient.cs](WebApiClient.cs) centralizes calls to [MiniCrm.WebApi](../MiniCrm.WebApi/ReadMe.md). Start with this file when tracing requests from the remote clients. The application hosts choose the API address and own their local session and UI.

See the [MiniCrm setup guide](../ReadMe.md#remote-desktop-and-web) for the API, certificate and client startup sequence.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Samples/MiniCrm/MiniCrm.RemClient"
```
