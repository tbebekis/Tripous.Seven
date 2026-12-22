# Tripous.Avalon.Desktop

Avalonia application infrastructure for Tripous data-entry applications.

## Code tour

- [Forms](Forms/) contains the shared data forms, form contexts, command tree and workspace tab handling.
- [ItemUi](ItemUi/) and [DataGrid](DataGrid/) bind Tripous descriptors to editors and list grids.
- [Dialogs](Dialogs/) and [System](System/) provide startup, settings and administrative UI.
- [Themes](Themes/) contains the desktop styles.

Start with the [desktop template](../Template%20Apps/DesktopTemplateApp/ReadMe.md) for a working host, or read the [desktop conventions](conventions.md) before extending the framework.

## Deleting from a list

The standard data form captures the selected row's ID and version before opening the confirmation dialog. For a module with `RequireRowVersionOnDelete` enabled, return the field named by `RowVersionFieldName` under its registered name in every list used for deletion. The column can be hidden.

Custom remote data sources should implement `IDataModule.DeleteAsync(RowId, ExpectedRowVersion)` and forward the captured version to [DataModule.Delete](../Tripous.RemoteOps/ReadMe.md#datamoduledelete). The default interface implementation throws when a version is supplied. After a conflict, refresh the list and let the user decide again.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous.Avalon.Desktop"
```
