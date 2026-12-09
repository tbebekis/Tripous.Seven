# MiniErp.Desktop

Avalonia forms and desktop registrations used by the direct MiniErp desktop host.

## Code tour

- [Registry](Registry/) contains the desktop form registrations.
- [DataForms](DataForms/) contains specialized ERP forms.
- [MiniErp.App](../MiniErp.App/ReadMe.md) owns startup, credentials and the desktop workspace. Use that host to exercise these forms with sample data.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Samples/MiniErp/MiniErp.Desktop"
```
