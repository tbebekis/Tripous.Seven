# Tripous.Seven

> This repository contains the companion source code for the forthcoming book **Data Entry and Business Applications - Beyond CRUD**.

<img src="Tripous.jpg" alt="The Tripous tripod logo" width="112" height="112">

Tripous.Seven is a largely **declarative .NET framework** for data-entry and business applications.

Developers describe tables, relationships, list queries, forms and reference selectors with descriptors. Tripous uses those declarations to build standard data-entry screens and generate the SQL that loads and saves a record and its details. Application code supplies business rules such as validation, pricing and document posting.

The data layer uses **provider-neutral SQL without an ORM** and supports six relational database engines. Avalonia desktop clients, ASP.NET Core web clients and HTTPS services can share the same application schema and business logic.

## NuGet packages

Both libraries work independently of the rest of Tripous.Seven. Run the command for your application from its project directory.

### Avalonia desktop

[Tripous.Avalon.Controls 7.26.1230.1](https://www.nuget.org/packages/Tripous.Avalon.Controls/7.26.1230.1) provides GroupGrid, PivotGrid and ChartControl for .NET 10. [Add the theme styles and bind your first grid](Tripous.Avalon.Controls/Tripous.Avalon.Controls/ReadMe.md).

```sh
dotnet add package Tripous.Avalon.Controls --version 7.26.1230.1
```

### ASP.NET Core web

[TripousJS 1.0.0](https://www.nuget.org/packages/TripousJS/1.0.0) provides JavaScript controls, CSS and SVG icons for ASP.NET Core 10. [Load the assets in Razor](https://github.com/tbebekis/TripousJS#use-the-assets-from-aspnet-core) or [try two-way data binding in plain HTML](https://github.com/tbebekis/TripousJS#your-first-tripousjs-project).

```sh
dotnet add package TripousJS --version 1.0.0
```

## Download the desktop apps

The latest GitHub Release includes self-contained **MiniCrm** and **MiniErp** desktop apps for **Linux x64** and **Windows x64**, with sample data and local SQLite. [Download MiniCrm and MiniErp](https://github.com/tbebekis/Tripous.Seven/releases/latest)

## Release versions

Tripous.Seven libraries and applications share the version in [Directory.Build.props](Directory.Build.props). In `7.YY.MMDD.N`, the first number identifies Tripous.Seven and the last counts releases on the same day, starting at 1. Write the month and day as one number without a leading zero. For example, December 30, 2026 starts with `7.26.1230.1`, followed by `7.26.1230.2`. January 1, 2027 starts with `7.27.101.1`. TripousJS has its own release cycle.

## Why Tripous?

Tripous takes its name from the tripod at Delphi, where the Pythia, Apollo’s priestess, sat to deliver her oracles. We borrowed the name for a reason familiar to anyone who writes SQL. You never quite know what a `SELECT` will return until you run it.

## What Can You Build With Tripous?

Tripous is designed for business applications where users work with related records and take them through a workflow. You can deliver the same application as an Avalonia desktop app or a desktop-style browser app, with business rules shared across both.

- **ERP and CRM systems** for customers, suppliers, products and day-to-day operations.
- **Sales and purchasing applications** for orders, deliveries, invoices, returns and credit notes.
- **Inventory and warehouse applications** for stock movements, reservations, transfers and counts.
- **Accounting and finance applications** for journal entries, receipts, payments and reconciliation.
- **Back-office applications** for master data, reference lists, settings and administrative work.
- **Reporting and inquiry tools** for filtering, grouping and exploring business data.

## MiniErp

Open a sales order in MiniErp, choose a customer and enter quantities and prices in the detail grid. You can turn the order into a delivery note and invoice the delivered items.

![MiniErp sales order for a coffee machine and espresso beans in Avalonia desktop with the Slate theme](MiniErpDesktop.png)

The browser client applies the same business rules to that order.

![The same two sales order lines in MiniErp Web with the Slate theme](MiniErpWeb.png)

MiniErp also covers purchases, inventory, finance, accounting and fixed assets. You can run either client locally or connect through the HTTPS API.

| Client | Direct database connection | Remote through HTTPS |
| --- | --- | --- |
| Avalonia desktop | [MiniErp.App](Samples/MiniErp/MiniErp.App/ReadMe.md) | [MiniErp.RemApp](Samples/MiniErp/MiniErp.RemApp/ReadMe.md) |
| ASP.NET Core and TripousJS | [MiniErp.WebApp](Samples/MiniErp/MiniErp.WebApp/ReadMe.md) | [MiniErp.WebRemApp](Samples/MiniErp/MiniErp.WebRemApp/ReadMe.md) |

The two remote clients use [MiniErp.WebApi](Samples/MiniErp/MiniErp.WebApi/ReadMe.md). The API and direct web host share the [MiniErp.RemoteOps](Samples/MiniErp/MiniErp.RemoteOps/ReadMe.md) handlers for documents, queries and dashboards. The [MiniErp guide](Samples/MiniErp/ReadMe.md) explains first-run setup, the optional SQLite sample data and how to start each host.

## Live Demos

- [MiniCrm](https://crm.tripous.dev/) for customers, contacts and activities.
- [MiniErp](https://erp.tripous.dev/) for sales, purchasing, inventory and accounting workflows.

The demos share data across visitors and reset daily. Please use fictional information only.

## How Tripous applications are built

A Tripous module describes what users see in the list and what they edit in a single item. A customer item, for example, can contain its customer record and several contacts. The list can use a separate query and filters. The item descriptor defines the key, fields and relationships that the runtime uses to load and save that customer and its contacts.

### Declare the module and fields

This abbreviated declaration follows the [MiniCrm Customer module](Samples/MiniCrm/MiniCrm.Lib/Registry/RegistryVersion1.Modules.cs). It declares the list SQL, the editable customer fields and a detail relationship through `Contact.CustomerId`. A standard form uses the descriptors to choose field editors and present the contacts as detail rows.

```csharp
ModuleDef Module = DataRegistry.AddModule("Customer", TitleKey: "Customers",
    ListSelectSql: @"select Id, Code, Name from Customer order by Name");

TableDef Customer = Module.Table;
Customer.Name = "Customer";
Customer.AddId();
Customer.AddString("Code", 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit);
Customer.AddString("Name", 128, Flags: FieldFlags.Required);

TableDef Contact = Customer.AddDetail("Contact", "Id", "CustomerId");
Contact.AddId();
Contact.AddString("CustomerId", 40, Flags: FieldFlags.Required | FieldFlags.Hidden);
Contact.AddString("FirstName", 64);
Contact.AddString("LastName", 64);
```

Write descriptors directly in C# or generate them from annotated SQL with [RegBuilder](#regbuilder). Both paths use the same runtime model.

### Generate item SQL and keep control of list queries

Tripous generates parameterized **SELECT by key, INSERT, UPDATE and DELETE** statements from table and field descriptors. The generated item queries follow the master-detail relationships. The data module manages the in-memory rows and saves changes to the item tree through a transaction.

Write list SELECTs when a screen needs particular columns, joins or sorting. A module can expose multiple list queries and declare filters for each one. The database provider handles dialect-specific details such as list row limits.

Local and remote saves share the same [detail ownership checks](Tripous.Data/ReadMe.md#detail-ownership-during-commit). For example, a customer commit cannot delete another customer's address by submitting its ID.

Set `ModuleDef.RowVersionFieldName` to enable optimistic concurrency on saves. Set `RequireRowVersionOnDelete` to `true` to [require the version the user saw before deletion](Tripous.Data/ReadMe.md#deleting-an-item). In that case, include the version field in the list SELECT. The grid can hide it.

### Target six relational databases

The data layer includes providers for **SQLite, Microsoft SQL Server, MySQL, PostgreSQL, Firebird and Oracle**. Versioned schemas and provider-neutral tokens such as `@NVARCHAR(96)`, `@DATE_TIME` and `@BOOL` let one declaration target different engines. Each provider translates the tokens and adapts generated SQL to its database dialect.

### Keep business rules in the data module

Data modules provide hooks for defaults, validation and application-specific behavior. A desktop or web host can use standard forms built from the descriptors or supply custom Avalonia forms, Razor views and JavaScript. In a remote deployment the HTTPS API runs the same data modules and checks permissions with the signed-in user's context.

## Framework libraries

| Project | Responsibility | Direct Tripous references |
| --- | --- | --- |
| [Tripous](Tripous/ReadMe.md) | Core types, registries, commands, localization, security and configuration helpers. | None |
| [Tripous.Data](Tripous.Data/ReadMe.md) | Database providers, schema execution, data modules, in-memory table trees and data descriptors. | `Tripous` |
| [Tripous.Logging](Tripous.Logging/ReadMe.md) | Logger, log entries and file listeners. | `Tripous` |
| [Tripous.Data.Logging](Tripous.Data.Logging/ReadMe.md) | Optional `DbLogListener` for `SYS_LOG`. | `Tripous.Data`, `Tripous.Logging` |
| [Tripous.RemoteOps](Tripous.RemoteOps/ReadMe.md) | Transport-neutral operation handlers and request and response contracts. | `Tripous.Data` |
| [Tripous.Avalon.Desktop](Tripous.Avalon.Desktop/ReadMe.md) | Avalonia forms, bindings, dialogs, commands and desktop workspace infrastructure. | `Tripous`, `Tripous.Data`, `Tripous.Avalon.Controls` |
| [Tripous.Avalon.Controls](Tripous.Avalon.Controls/ReadMe.md) | GroupGrid, PivotGrid and ChartControl for Avalonia applications. | None |
| [Tripous.Web](Tripous.Web/ReadMe.md) | ASP.NET Core integration and WebDesk form and workspace infrastructure. | `Tripous.RemoteOps` |

Choose logging in the application host. For file logging, reference [Tripous.Logging](Tripous.Logging/ReadMe.md). To write to `SYS_LOG`, reference [Tripous.Data.Logging](Tripous.Data.Logging/ReadMe.md) and register `DbLogListener` after the system schema is ready. Creating the table alone does not start logging.

## Avalonia controls

The controls library can be used in Avalonia applications independently of the Tripous data layer. The [controls guide](Tripous.Avalon.Controls/ReadMe.md) links to the design notes, demos and tests.

### GroupGrid

A business data grid with grouping, sorting, filters, summaries and in-place editing.

![GroupGrid with grouped rows and summaries](Tripous.Avalon.Controls/Docs/Images/GroupGrid.png)

### PivotGrid

A pivot grid for row and column axes, measures and aggregates.

![PivotGrid with rows, columns and measures](Tripous.Avalon.Controls/Docs/Images/PivotGrid.png)

### ChartControl

A chart control for flat result sets with category and series grouping and aggregation.

![ChartControl in an Avalonia application](Tripous.Avalon.Controls/Docs/Images/ChartControl.png)

## Samples and templates

- [Desktop Demos](Desktop%20Demos/ReadMe.md) starts with a window and progresses through SQLite data entry, filters, lookups and application settings.
- [MiniCrm](Samples/MiniCrm/ReadMe.md) demonstrates master-detail forms for customers, contacts and activities in direct and remote desktop and web clients.
- [MiniErp](Samples/MiniErp/ReadMe.md) demonstrates document workflows and business modules spanning sales, purchases, inventory and accounting.
- [Application templates](Template%20Apps/ReadMe.md) provide four client starters, a shared application library and a Web API starter for the remote clients.

## RegBuilder

RegBuilder turns annotated `CREATE TABLE` statements into C# schema versions and registry files. The **Data** target generates modules, lookups, locators and code providers. The **Desktop** and **Web** targets generate form registrations for Avalonia and WebDesk.

Run it from the terminal with a settings file, open a settings file in the desktop UI, or paste SQL into the editor to preview and copy the output. See the [user guide](Tools/RegBuilder/ReadMe.md) and [syntax reference](Tools/RegBuilder/RegBuilderSyntax.md).

### Resource Reservations sample

[RegBuilder.Sample](Tools/RegBuilder.Sample/ReadMe.md) is a Tripous Avalonia application for booking rooms, laptops and projectors. It demonstrates generated forms, a reservation with detail lines, a resource locator and a snapshot of the selected resource name.

The declarations live in [Schema1.sql](Tools/RegBuilder.Sample/Schema1.sql). Edit that file and regenerate the C# in `Registry/` when a declaration changes. Run the sample from the repository root.

```bash
dotnet run --project Tools/RegBuilder.Sample
```

## Repository layout

```text
Tripous.Seven/
├── Tripous/                   Core framework
├── Tripous.Data/              Schemas, providers and data modules
├── Tripous.Logging/           Logging and listeners
├── Tripous.Data.Logging/      Optional database listener
├── Tripous.RemoteOps/         Remote operation handlers
├── Tripous.Avalon.Desktop/    Avalonia desktop infrastructure
├── Tripous.Avalon.Controls/   GroupGrid, PivotGrid and ChartControl
│   ├── Docs/
│   ├── Demos/
│   └── Tests/
├── Tripous.Web/               ASP.NET Core and WebDesk
├── Tests/
│   ├── Tripous.Tests/         Framework tests
│   └── Tripous.Avalon.Desktop.Tests/   Desktop tests
├── Desktop Demos/             Small runnable desktop examples
├── Samples/
│   ├── MiniCrm/
│   └── MiniErp/
├── Template Apps/             Direct and remote application starters
├── Tools/
│   ├── RegBuilder/
│   ├── RegBuilder.Lib/
│   ├── RegBuilder.Sample/
│   └── RegBuilder.Tests/
└── Tripous.Seven.slnx
```

## TripousJS

[TripousJS](https://github.com/tbebekis/TripousJS) is a standalone JavaScript and CSS library for desktop-style data entry in the browser. It provides data binding, editable grids, form controls, lookups, menus and dialogs.

[Explore the interactive TripousJS demos](https://tbebekis.github.io/TripousJS/) to try the controls and data binding in the browser.

Tripous.Seven supplies the .NET side of a web application. Its WebDesk layer prepares the workspace and form definitions and runs data operations on the server. TripousJS renders the interactive workspace in the browser and binds the controls to the records the server supplies. Both the direct web hosts and the remote web clients use it.

The web projects reference the sibling `TripousJS.Assets` project, which supplies the JavaScript bundles, styles and images served under `/_content/TripousJS/`. Clone [TripousJS](https://github.com/tbebekis/TripousJS) into the same parent folder as Tripous.Seven when building the web projects from source.

```text
parent/
├── Tripous.Seven/
└── TripousJS/
```

## Getting started

Install the .NET 10 SDK and open [Tripous.Seven.slnx](Tripous.Seven.slnx), or run a project from the repository root.

```bash
dotnet run --project "Desktop Demos/01-hello-tripous"
```

For the browser applications, set up the [sibling TripousJS repository](#tripousjs) first.

The [MiniCrm](Samples/MiniCrm/ReadMe.md#run-the-samples-in-development) and [MiniErp](Samples/MiniErp/ReadMe.md#run-the-samples-in-development) guides cover HTTPS and the launch profiles for direct and remote clients.

### Automated tests

```bash
dotnet test Tests/Tripous.Tests
dotnet test Tests/Tripous.Avalon.Desktop.Tests
dotnet test Samples/MiniErp/MiniErp.Tests
dotnet test Tools/RegBuilder.Tests
```

## License

Tripous.Seven is distributed under the [MIT License](LICENSE).

Desktop applications include the Inter typeface via `Avalonia.Fonts.Inter`. The [Inter copyright notice and SIL Open Font License 1.1](Licenses/Inter.txt) accompany desktop builds and published applications.
