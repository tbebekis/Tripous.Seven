# MiniCrm.Lib

MiniCrm.Lib is the shared data library for the Mini CRM sample. [MiniCrm.App](../MiniCrm.App/ReadMe.md) uses it to run the classic desktop client directly against the configured database. The library depends on `Tripous.Data`.

| File | Responsibility |
| --- | --- |
| [Registry.cs](Registry/Registry.cs) | Registers schema versions for a named connection and registers shared data descriptors. |
| [Schema.sql](Registry/Schema.sql) and [SchemaVersion1.cs](Registry/SchemaVersion1.cs) | Describe and register the Customer, Contact, Activity Type and Activity tables. The host applies the Tripous System Schema separately. |
| [RegistryVersion1.cs](Registry/RegistryVersion1.cs) | Registers business and system modules, list queries and filters, lookups, locators and shared configuration. |
| [AppDataModule.cs](DataModules/AppDataModule.cs) | Supplies defaults for new records, including the configured default activity type. |
| [SampleData.cs](SampleData.cs) | Installs example records, localization data and a customer number series. The installation marker is committed with the sample rows. |

The Customer module owns Contact and Activity detail rows. Both details also have standalone data modules. Activity Type is a lookup, while Customer and Contact are locators that return IDs and display fields. The desktop host uses these registrations to build its forms and supplies the session's `UserContext` when opening a module.

[The Contact locator](Registry/RegistryVersion1.Locators.cs) reads `CustomerId` from the current Activity row, both in the standalone editor and in the Customer detail grid. It offers only that customer’s contacts. Without a customer it returns no matches, even for an exact contact ID.

## Build and use

```bash
dotnet build Samples/MiniCrm/MiniCrm.Lib
```

The direct desktop and web hosts register these descriptors locally. The [Web API](../MiniCrm.WebApi/ReadMe.md) uses the same library for remote requests.
