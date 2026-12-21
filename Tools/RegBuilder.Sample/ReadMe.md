# RegBuilder.Sample

Resource Reservations is a Tripous Avalonia desktop sample. It demonstrates how to turn a database schema into a working set of Tripous data-entry modules and forms without maintaining separate hand-written registrations for every table, field, lookup and locator.

The sample manages rooms, laptops and projectors. Users create reservations with one or more resource lines. A new line defaults its assigned user to the reservation's requester, and choosing a resource captures its current name on the line. The assigned user is the person responsible for the resource.

[AppHost.Startup.cs](AppHost.Startup.cs) registers `DbLogListener` from [Tripous.Data.Logging](../../Tripous.Data.Logging/ReadMe.md) and logs a startup message to `SYS_LOG`. The host owns this registration so regenerating the descriptors leaves it intact.

## Run the sample

From the repository root with the .NET 10 SDK:

```bash
dotnet run --project Tools/RegBuilder.Sample
```

The sample initializes its own SQLite database, `reservations.db3`, in the `RegBuilder.Sample` folder under the user's local application data directory. On first run, create the initial account. After sign-in, open **Resource Categories**, **Resources** or **Reservations** from the sidebar. The desktop workspace includes tabbed forms, a toolbar, theme selection, a status bar and an application log.

## Change the schema or descriptors

Edit [Schema1.sql](Schema1.sql). The `CREATE TABLE` statements define the database tables, and the comments declare Tripous metadata such as modules, field groups, lookups, locators, numbering and the reservation master-detail relationship.

**Do not edit the generated files in [Registry](Registry/) by hand.** RegBuilder replaces them on regeneration. To change a title, field flag, relationship or other generated declaration, edit its metadata in the SQL source and rerun the generator.

```bash
dotnet run --project Tools/RegBuilder -- Tools/RegBuilder.Sample/RegBuilder.settings.json
dotnet build Tools/RegBuilder.Sample
```

You can also open [RegBuilder.settings.json](RegBuilder.settings.json) in the RegBuilder desktop UI and select **Generate and copy**. This configuration generates `SchemaVersion1.cs` and the `RegistryVersion1` partial files, including the desktop form registrations.

The sample keeps application behavior in handwritten code. [ReservationDataModule.cs](ReservationDataModule.cs) supplies the requester and assigned-user defaults, [ReservationStatus.cs](ReservationStatus.cs) defines the enum used by the selector, and [SampleData.cs](SampleData.cs) supplies the example catalog. The [AppHost](AppHost.cs) partials initialize the database, register the generated declarations, and connect them to the desktop workspace.

For an existing database, use a new schema version for schema changes that must be applied to that database. Editing the SQL for version 1 and regenerating its C# files does not rerun version 1 on a database where it has already been applied.

See the [RegBuilder user guide](../RegBuilder/ReadMe.md) and [syntax reference](../RegBuilder/RegBuilderSyntax.md).

## Try a reservation

- Open **Resource Categories** and **Resources** to inspect the seeded catalog.
- In **Reservations**, create a draft, fill in Purpose and the schedule, and add a resource line.
- Select a resource with the locator. Check that the line displays its copied resource name and defaults the assigned user to the requester.
- Save and reopen the draft to check those values.
