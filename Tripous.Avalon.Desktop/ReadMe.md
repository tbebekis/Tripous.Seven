# Tripous.Avalon.Desktop

Avalonia application infrastructure for Tripous data-entry applications.

## Code tour

- [Forms](Forms/) contains the shared data forms, form contexts, command tree and workspace tab handling.
- [ItemUi](ItemUi/) and [DataGrid](DataGrid/) bind Tripous descriptors to editors and list grids.
- [Dialogs](Dialogs/) and [System](System/) provide startup, settings and administrative UI.
- [Themes](Themes/) contains the desktop styles.

Start with the [desktop template](../Template%20Apps/DesktopTemplateApp/ReadMe.md) for a working host, or read the [desktop conventions](conventions.md) before extending the framework.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous.Avalon.Desktop"
```
