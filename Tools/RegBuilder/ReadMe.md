# RegBuilder

RegBuilder turns annotated SQL table declarations into the C# schema versions and descriptors a Tripous application needs. Its generated code keeps tables, modules, lookup sources, locators and form registrations in sync with the SQL source. The tool is a single Avalonia application. Its `Main` method runs in terminal mode when given a settings file and opens the desktop UI when started without one.

## Generation modes

1. **Settings file passed to `Main`.** Run in the terminal, generate declarations from the configured schema files, and copy the generated files to the destination folders defined in the settings file.
2. **Settings file selected in the UI.** Choose a settings file in the desktop UI, generate declarations from its configured schema files, and copy the generated files to their configured destinations.
3. **Literal SQL in the UI.** Enter or paste one or more `CREATE TABLE` statements in the desktop editor. RegBuilder displays the generated declarations in separate output tabs for review and manual copying.

All three modes use the same schema syntax and generation rules.

See [RegBuilderSyntax.md](RegBuilderSyntax.md) for the full grammar, supported metadata and examples.

## Running RegBuilder

Use the .NET 10 SDK and run the commands below from the repository root. Start the desktop UI with:

```bash
dotnet run --project Tools/RegBuilder
```

Choose **Settings file** to open an existing JSON file or select one from **Recent Settings Files**. **Insert** creates a settings file. **Edit** opens the selected file in a project editor, where you can add or remove projects and save the changes. **Delete** removes the selected settings file from disk after confirmation.

**Generate and copy** writes the generated files and displays them in source tabs. To preview literal SQL, choose **Paste SQL**, then paste into **CREATE TABLE statements** or select **Paste from clipboard**, enter the namespace and schema version, and select **Generate**. A successful preview switches to **Settings file**, where **Generated files** displays the output. **Copy selected output** copies the selected tab’s text. For files written to disk, **Open output folder** opens the directory of the selected file. The **Project Log** tab lists the files from the current run, and the log at the bottom records activity across runs.

Pass a settings file after `--` to run the same file generation from a terminal.

```bash
dotnet run --project Tools/RegBuilder -- Tools/RegBuilder.Sample/RegBuilder.settings.json
```

For an already built executable, pass the path directly. The process prints the generated paths on success and returns a nonzero exit code for errors. Successful terminal generation requires no display server.

```bash
dotnet Tools/RegBuilder/bin/Debug/net10.0/RegBuilder.dll Tools/RegBuilder.Sample/RegBuilder.settings.json
```

## Settings file

The [sample settings](../RegBuilder.Sample/RegBuilder.settings.json) contain a `Projects` array. Each entry supplies `SchemaFilePath`, `NamespaceName`, `SchemaVersion`, and `OutputFolderPath`. Relative paths are resolved from the settings file's directory. RegBuilder creates the destination directories as needed and replaces generated files with matching names.

`TargetNames` selects any combination of `Data`, `Desktop` and `Web`. Omitting it selects Data and Desktop. **Output JSON** previews the artifacts and destination for each selected target.

```json
{
  "Projects": [
    {
      "SchemaFilePath": "Schema1.sql",
      "NamespaceName": "RegBuilder.Sample",
      "SchemaVersion": 1,
      "OutputFolderPath": "Registry",
      "TargetNames": ["Data", "Desktop"]
    }
  ]
}
```

Each project uses its configured output folder for all selected targets. Generation checks for conflicting output filenames across the settings file before writing. Literal SQL preview generates the default Data and Desktop output set without reading a settings file.


### Web forms

Select **Web** to generate `RegistryVersionN.WebForms.cs`. Include it in a web host that references `Tripous.Web`, and call `RegisterWebForms()` during startup before creating the web commands. The host supplies the Razor views and JavaScript assets. By default, the registrations use `/Views/WebForms/WebDataForm.cshtml` and `tp.WebDataForm`, following the MiniCrm WebApp setup. Use `WebForm:` for a custom form name or Razor view and `WebItemPage:` to set the item view on the descriptor. The host can configure its own JavaScript form class after registration.

### Successive schema and descriptor versions

Use **Project 1**, **Project 2**, and subsequent entries in the settings editor to define successive schema and descriptor versions for the same application. Set each entry’s **Schema File Path** and **Schema Version** explicitly. For example, Project 1 can use `Schema1.sql` with version `1`, and Project 2 can use `Schema2.sql` with version `2`. With **Data** and **Desktop** selected, RegBuilder generates `SchemaVersion1.cs` and the `RegistryVersion1` descriptor files for the first entry, then `SchemaVersion2.cs` and the `RegistryVersion2` descriptor files for the second.

The number on the project tab shows its position in the settings file. The **Schema Version** field determines the version in the generated filenames and class names. If a later schema refers to tables introduced in an earlier version, add the earlier SQL file to **Reference SQL Files** for the later entry.

### Reference SQL files and assemblies

| Settings editor | JSON property | Purpose |
| --- | --- | --- |
| **Reference SQL Files** | `ReferenceFilePaths` | Read older schemas or system-table definitions so the current schema can refer to their tables in foreign keys, lookups and locators. RegBuilder skips generation for tables defined in these files. |
| **Reference Assemblies** | `AssemblyFilePaths` | Read .NET assembly metadata so a short SQL declaration such as `Enum ReservationStatus` can resolve to the fully qualified name of a public top-level enum in another project. |

Use one path per line in each editor field, or a string array in JSON. Paths are relative to the settings file unless absolute. The settings editor and terminal use the same rules.

Build the project that defines the enum first and point **Reference Assemblies** to its DLL. When two referenced assemblies contain enums with the same short name in different namespaces, write the qualified name in SQL, for example `Enum Reservations.ReservationStatus`. A short name with no assembly match remains available for C# resolution in the generated project’s namespace. The project that compiles the generated C# still needs its normal project or assembly reference to the enum. RegBuilder reads metadata without loading or running the DLL.

## Avalonia sample

The [resource reservations sample](../RegBuilder.Sample/ReadMe.md) builds from the C# files generated from its [Schema1.sql](../RegBuilder.Sample/Schema1.sql). Run it from the repository root:

```bash
dotnet run --project Tools/RegBuilder.Sample
```

The application creates a local SQLite database in the `RegBuilder.Sample` folder under the user's local application data directory. On first run, create the initial account. The sample opens the standard Tripous desktop workspace after sign-in. Use the sidebar commands to open the generated Resource Category, Resource and Reservation forms in tabs. The toolbar provides the theme selector and controls for the sidebar and log. The status bar shows the application version, database connection and signed-in account. The Setup and System groups contain the standard administrative commands available to the account.

## Generated files and startup order

| Target | Generated files | Purpose |
| --- | --- | --- |
| Data | `SchemaVersionN.cs` | Registers the application tables and seeds code providers. |
| Data | `RegistryVersionN.cs` | Declares the descriptor version. |
| Data | `RegistryVersionN.CodeProviders.cs`, `RegistryVersionN.LookupSources.cs`, `RegistryVersionN.Lookups.cs`, `RegistryVersionN.Locators.cs`, `RegistryVersionN.Modules.cs` | Registers the data descriptors used by the application. |
| Desktop | `RegistryVersionN.Forms.cs` | Registers Avalonia forms through `RegisterForms()`. |
| Web | `RegistryVersionN.WebForms.cs` | Registers WebDesk forms through `RegisterWebForms()`. |

Register and apply the schema during database initialization. During descriptor registration, make lookup source types available before registering the lookups, then register locators and modules before resolving their references. Register desktop or web forms after their modules. The sample's [startup](../RegBuilder.Sample/AppHost.Startup.cs) and [form registration](../RegBuilder.Sample/AppHost.Forms.cs) show the order for a desktop application.

Treat generated files as build inputs that can be replaced. Change the SQL declarations and regenerate them. Keep custom application classes, business rules and startup code in separate files. If a target is removed from the settings, review previously generated artifacts in its output folder and remove obsolete files as appropriate.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| A foreign-key target is unknown | Include its declaration in the schema or list the schema that defines it under **Reference SQL Files**. |
| An enum or custom class fails to compile | Check its C# name and the consuming project's references. Use the qualified enum name if reference assemblies contain ambiguous short names. |
| Several projects generate the same output file | Give successive versions distinct version numbers or choose separate output folders. |
| Generation succeeds but an existing database still has the old schema | Register a new schema version and apply it through the application's schema startup. |
| **Open output folder** is disabled | Select an artifact generated from a settings file. Literal SQL preview keeps its output in memory. |

## Generator library and tests

The [generator library](../RegBuilder.Lib/ReadMe.md) documents the entry points shared by desktop and terminal mode. Run its [regression tests](../RegBuilder.Tests/ReadMe.md) after changing the parser, descriptor emitters or settings workflow.

```bash
dotnet test Tools/RegBuilder.Tests
```
