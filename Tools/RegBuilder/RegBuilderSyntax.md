# RegBuilder syntax

This reference describes the SQL and metadata accepted by RegBuilder for Tripous.Seven. All three generation modes share the parser. The final section lists draft declarations that still lack generator support.

## Metadata levels

- **Module level** describes a module rooted at the declared table. Each `Module:` starts a block and a table can root several modules. Prefer starting a top-table header with its first `Module:` block for readability. Starting with `Table:` is also valid.
- **Table level** describes the table and applies to all its module blocks. `Table:` may appear before the module blocks or with the other table-level entries after them.
- **Field level** describes a column. It follows the column declaration as a line comment. A detail uses `Master` on its foreign-key field to identify its immediate master. Following those links resolves the top table, whether the detail is one level down or several.

Square brackets in the formal syntax mean optional text, except for the quoted brackets in the field-flags rule. Braces mean repetition and a vertical bar separates alternatives.

```text
schema          = table { table }
module-entry    = "Module:" ( "Default" | module-name [ module-class ] )
table           = [ header ] CREATE TABLE table-reference "(" sql-table-body ")" [ ";" ]
table-reference = table-name | "{TableName}"
header          = "/*" header-entries "*/"
header-entries  = { table-name-entry | module-block | table-entry }
table-name-entry = "Table:" table-name
module-block    = module-entry { module-option }
field-metadata  = "--" field-entry { ";" field-entry } [ "--" human-comment ]
field-flags     = "[" flag-name { "," flag-name } "]"
code-options    = [ Draft ] [ pattern [ provider-name ] ]
lookup-source   = "TableName:" table-name | "EnumName:" enum-name | "ClassName:" class-name
locator-option  = "ClassName:" class-name | "Form:" form-name | "WebForm:" form-name
```

The SQL table body contains column declarations and constraints. Use one `CREATE TABLE` per declaration. Keep the table header in a block comment immediately above its statement. Module options belong to the preceding `Module:` in that header. The tables below enumerate module options, table entries and field entries. A plain comment on a field can be written as `-- -- Human comment` to leave the metadata part empty.

## Table name and placeholder

`Table: Product` declares the table name once. `{TableName}` refers to that table within its SQL statement, including in constraint names. The generated C# keeps the table name in one local `TableName` value and reuses it in the interpolated SQL.

```sql
/*
Module: Product
AppModule: Inventory
Table: Product
*/
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,
    Code @NVARCHAR(40) @NOT_NULL,
    Name @NVARCHAR(96) @NOT_NULL,
    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code)
);
```

Literal SQL such as `CREATE TABLE Product (...)` can omit `Table:`. Each header can declare `Table:` once. A placeholder in the table-name position requires that declaration. If a literal name and `Table:` are both supplied, they must refer to the same table.

## Module-level metadata

A module block can set its navigation group with `AppModule:`. This is the application's navigation category, such as Sales or Inventory. The field-level `Group` still places fields together in the item editor.

| Formal syntax | Example | Meaning |
| --- | --- | --- |
| `Module: ( Default \| module-name [ module-class ] )` | `Module: SalesOrder SalesOrderDataModule` | Declares a module with this table as its root. `Default` uses the SQL table name. |
| `AppModule: category-name` | `AppModule: Sales` | Places the module in Sales in application navigation. |
| `Form: ( DataForm \| form-name [ form-class ] )` | `Form: SalesOrder SalesOrderForm` | Declares the desktop form. `DataForm` uses the default form for the module. |
| `ItemPage: item-page-class` | `ItemPage: TradeItemPage` | Sets the edit part of the desktop form, where a user views, inserts or edits one record and its details. |
| `WebForm: ( WebDataForm \| form-name [ view-name ] )` | `WebForm: SalesOrder /Views/WebForms/WebDataForm.cshtml` | Declares the web form or uses the default web form. |
| `WebItemPage: view-name` | `WebItemPage: /Views/WebForms/TradeItemPage.cshtml` | Sets the edit part of the web form when it uses a custom item view. |
| `SecurityLevel: user-level` | `SecurityLevel: Admin` | Sets the module's access level. |
| `Code: code-options` | `Code: Draft SO-YYYY-XXXXXX SalesOrder` | Sets numbering for this module. |
| `ListWhere: sql-condition` | `ListWhere: DocumentType.ModuleName = 'SalesOrder'` | Adds a condition to the generated list SELECT. Omit the `WHERE` keyword. |
| `FilterFields: field-name { "," field-name }` | `FilterFields: Code, TradeDate, Person__Name` | Selects and orders filters by the names in the final list SELECT. |
| `RowVersionFieldName: field-name` | `RowVersionFieldName: RowVersion` | Enables optimistic concurrency for item saves through this module. The field must be a column of the module's top table. |
| `RequireRowVersionOnDelete: true or false` | `RequireRowVersionOnDelete: true` | Requires the version read by the caller for deletion. Defaults to false. Enabling this requires `RowVersionFieldName` in the same module. |

Declare `RowVersionFieldName` once in the relevant `Module:` block and define the column in the table, for example `RowVersion @NVARCHAR(36) @NOT_NULL`. Tripous stores a GUID string in this column. The field must participate in inserts and updates, so omit `NoInsertUpdate`. Use `[Hidden]` to hide the field in generated editors. For existing data, populate the column with a valid GUID for each row before enabling the option. Apply the same rule to rows inserted directly by seed SQL.

Declare `RequireRowVersionOnDelete` at most once per module. When enabled, include the version field under its registered name in handwritten list queries used for deletion. When disabled, the server still checks any supplied version.

When `Form:` is omitted, the desktop form uses the module name. A web form name defaults to the resolved desktop form name. Use `WebForm: WebDataForm` for the default web form and `WebForm: SalesOrder /Views/WebForms/SalesOrder.cshtml` for a named form with a custom view.

`Code: SO-YYYY-XXXXXX SalesOrder` creates just the `SalesOrder` provider. Adding `Draft` also creates `DRAFT-SalesOrder` with the pattern `DRAFT-SO-YYYY-XXXXXX`. A field-level `Code` is the fallback when the module has no `Code:` declaration. Omit the pattern to use `{XXXXXX}`. Use `YYYY`, `YY`, `MM`, `DD`, `WW`, `Q`, `S` or runs of `X` as standalone tokens, or place tokens in braces such as `SO-{YYYY}-{XXXXXX}`. RegBuilder normalizes standalone tokens into Seven's brace syntax. Reusing the same provider name requires the same pattern.

## SQL types and constraints

Tripous SQL providers expand [SQL type and constraint tokens](../../Tripous.Data/SqlTypeTokens.cs) when they apply the schema. The table shows the portable type tokens alongside the literal type spellings recognized by the RegBuilder module generator.

| Type family | Tripous tokens | Literal SQL spellings recognized by RegBuilder |
| --- | --- | --- |
| String | `@NVARCHAR(n)`, `@VARCHAR(n)` | `NVARCHAR(n)`, `VARCHAR(n)`, `NCHAR(n)`, `CHAR(n)` |
| Integer | `@INT64` | `INT`, `INTEGER`, `SMALLINT`, `BIGINT` |
| Boolean | `@BOOL` | `BOOL`, `BOOLEAN` |
| Date and time | `@DATE`, `@DATE_TIME` | `DATE`, `DATE_TIME`, `DATETIME`, `TIMESTAMP` |
| Decimal and floating point | `@DECIMAL`, `@DECIMAL_(p,s)`, `@FLOAT` | `DECIMAL(p,s)`, `DECIMAL_(p,s)`, `NUMERIC(p,s)`, `FLOAT`, `DOUBLE`, `REAL` |
| Binary and text blobs | `@BLOB`, `@BLOB_TEXT`, `@NBLOB_TEXT` | `BLOB`, `BLOB_TEXT`, `NBLOB_TEXT`, `TEXT` |

RegBuilder maps both `@INT64` and `BIGINT` to `DataFieldType.Int64`. Prefer `@INT64` for portable DDL. It expands to `integer` on SQLite.

| Constraint or modifier | Purpose |
| --- | --- |
| `@NOT_NULL` | Requires a value. |
| `@NULL` | Allows a null value. |
| `@PRIMARY_KEY` | Adds only the `PRIMARY KEY` constraint. RegBuilder recognizes both inline `@PRIMARY_KEY` and literal `PRIMARY KEY` for modules, details, lookups and locators. |
| `@AUTO_INC` | Modifies a declared integer type. It supplies neither the type nor a primary key. |

Declare foreign keys in SQL so RegBuilder can resolve relationships and order table creation. Use `DEFAULT` for database defaults. Simple scalar defaults such as `0` and `1` also become descriptor defaults where applicable.

### Primary keys and generated values

Declare the type first. RegBuilder derives the field type from that declaration and preserves the tokens in the generated schema. Only the provider expands them. These are three alternative column definitions.

```sql
Id @NVARCHAR(40) @NOT_NULL @PRIMARY_KEY
Id INTEGER @NOT_NULL @PRIMARY_KEY
Id INTEGER @AUTO_INC @NOT_NULL @PRIMARY_KEY
```

| Provider | Expansion of `@AUTO_INC` |
| --- | --- |
| SQLite | Empty string |
| SQL Server | `identity(1,1)` |
| MySQL | `auto_increment` |
| PostgreSQL, Firebird, Oracle | `generated by default as identity` |

SQLite generates values for an `INTEGER PRIMARY KEY` in a rowid table even without the modifier. The exact type matters. A literal `INT` or `BIGINT` does not provide this behavior. SQLite may reuse deleted rowids. Use explicit SQLite `INTEGER PRIMARY KEY AUTOINCREMENT` when automatic reuse must be prevented.

MySQL requires an index on the generated column. PostgreSQL identity syntax requires version 10 or later. Oracle identity syntax is available for explicit DDL. Tripous still uses sequences for Oracle integer keys. The modifier does not change `OidMode` or configure key retrieval.

**Migration** Older mappings sometimes supplied the type or generated values implicitly. Replace standalone `Id @PRIMARY_KEY` or `Id @AUTO_INC PRIMARY KEY` with an explicitly typed definition above, choosing generation deliberately. Check existing schema sources before replaying them. Existing database tables are unchanged.

### Example with all type families and tokens

This schema example collects the portable tokens and literal type spellings from the tables above. For a real schema, choose literal spellings valid for your database provider.

```sql
CREATE TABLE SqlTypeExamples (
    Id INTEGER @AUTO_INC @NOT_NULL @PRIMARY_KEY,
    UnicodeName @NVARCHAR(96) @NOT_NULL,
    ShortCode @VARCHAR(24) @NOT_NULL,
    Counter64 @INT64 @NULL,
    IsActive @BOOL DEFAULT 1 @NOT_NULL,
    EffectiveDate @DATE @NULL,
    RecordedAt @DATE_TIME @NULL,
    DefaultAmount @DECIMAL @NULL,
    PreciseAmount @DECIMAL_(18,4) @NULL,
    Reading @FLOAT @NULL,
    BinaryContent @BLOB @NULL,
    PlainNotes @BLOB_TEXT @NULL,
    UnicodeNotes @NBLOB_TEXT @NULL,

    LiteralUnicodeName NVARCHAR(96) NULL,
    LiteralCode VARCHAR(24) NULL,
    LiteralUnicodeInitial NCHAR(1) NULL,
    LiteralInitial CHAR(1) NULL,
    LiteralInt INT NULL,
    LiteralInteger INTEGER NULL,
    LiteralSmallInt SMALLINT NULL,
    LiteralBigInt BIGINT NULL,
    LiteralBool BOOL NULL,
    LiteralBoolean BOOLEAN NULL,
    LiteralDate DATE NULL,
    LiteralDateTimeMacroName DATE_TIME NULL,
    LiteralDateTime DATETIME NULL,
    LiteralTimestamp TIMESTAMP NULL,
    LiteralDecimal DECIMAL(18,4) NULL,
    LiteralDecimalMacroName DECIMAL_(18,4) NULL,
    LiteralNumeric NUMERIC(18,4) NULL,
    LiteralFloat FLOAT NULL,
    LiteralDouble DOUBLE NULL,
    LiteralReal REAL NULL,
    LiteralBlob BLOB NULL,
    LiteralBlobText BLOB_TEXT NULL,
    LiteralUnicodeBlobText NBLOB_TEXT NULL,
    LiteralText TEXT NULL
);
```

## Table-level metadata

| Formal syntax | Example | Meaning |
| --- | --- | --- |
| `Reference` | `Reference` in the `SYS_APP_USER` header | Makes an existing table available to the schema resolver. |
| `FieldGroups: group-name { "," group-name }` | `FieldGroups: Billing, Shipping, Notes` | Orders groups in the item editor. `General` comes first. |
| `IsLookup [ ":" ( true \| false ) ]` | `IsLookup: false` | Overrides automatic lookup-table detection. A bare `IsLookup` enables it. |
| `IsReadOnly` | `IsReadOnly` in the header of an inquiry table | Marks the generated declaration read-only. |

### Reference tables

**RegBuilder generates neither schema nor descriptors for a reference table itself.** The table already exists in the database. Its declaration supplies the columns and keys RegBuilder needs to resolve foreign keys, joins, lookups, locators and snapshots for application tables. A generated application table keeps its declared foreign key and can have a lookup or locator that points to the existing reference table.

```sql
/*
Table: SYS_APP_USER
Reference
*/
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,
    UserName @NVARCHAR(64) @NOT_NULL,
    FullName @NVARCHAR(96) @NOT_NULL
);
```

For a separate file of existing tables, list the file in **Reference SQL Files**. Its tables are treated as references automatically, so you can also point to an earlier application schema without modifying its declarations.

## Field-level metadata

| Formal syntax | Example | Meaning |
| --- | --- | --- |
| `Master [ OneToOne ]` | `TradeId @NVARCHAR(40) @NOT_NULL, -- Master` | Uses the column's FK to find the immediate master. `Master OneToOne` declares a single-row detail. |
| `Lookup [ lookup-name [ lookup-source ] ]` | `-- Lookup Customer TableName:Person` | Uses a small in-memory selector. A source may be `TableName:name`, `EnumName:name` or `ClassName:name`. |
| `Enum [ enum-name ]` | `-- Enum TradeStatus` | Uses an enum-backed selector. |
| `Locator [ locator-name { locator-option } ]` | `-- Locator Customer Form:Person WebForm:Person` | Uses a searchable selector. Options are `ClassName:name`, `Form:name` and `WebForm:name`. |
| `Code code-options` | `-- Code PRD-XXXXXX` | Defines a numbering provider for the field, without a draft provider in this example. |
| `Group group-name` | `-- Group Billing` | Places the field in an item editor group. |
| `Snapshot source-table "." source-field` | `-- Snapshot Product.Code` | Stores a copy of the source field on the current record. |
| `TitleKey text` | `-- TitleKey Supplier Product Code` | Sets the resource key or fallback display title. |
| `Memo` | `Notes @NBLOB_TEXT @NULL, -- Memo` | Uses a multiline editor. |
| `LargeMemo` | `Remarks @NBLOB_TEXT @NULL, -- LargeMemo` | Uses the large multiline editor. |
| `field-flags` | `-- [Required, ReadOnlyEdit]` | Uses named values from the Seven `FieldFlags` enum. |

For example, declare a required field that becomes read-only after insertion.

```sql
ExternalRef @NVARCHAR(48) @NOT_NULL, -- TitleKey Supplier Reference; Group Purchasing; [Required, ReadOnlyEdit] -- Provided when the record is created
```

The generated editor requires a value on insert and displays it read-only when editing an existing record. SQL nullability is declared separately by `@NOT_NULL`. Use the names from Seven's [FieldFlags enum](../../Tripous.Data/Registry/FieldFlags.cs). Frequently used flags include `Hidden`, `ReadOnly`, `ReadOnlyUI`, `ReadOnlyEdit` and `Required`. The generator also derives `Required` from non-nullable fields and `Boolean` from boolean types.

For list columns and filters, an integer marked `[Boolean]` has the same logical semantics as `@BOOL`. Zero and null are false, every nonzero integer is true. The generated editor uses canonical defaults for numeric literals, including negative values. The SQL declaration retains its original database default. Ordinary integers, enums and bit masks retain numeric filters unless explicitly marked Boolean.

A lookup backed by a C# enum can use `Enum ReservationStatus`, `Enum MyApp.Domain.ReservationStatus`, or a named lookup such as `Lookup Status EnumName:MyApp.Domain.ReservationStatus`. Reference Assemblies help resolve short enum names, as described in the [user guide](ReadMe.md#reference-sql-files-and-assemblies). The C# project that consumes the output supplies any named enum or class.

For snapshots, declare a foreign key to the source table and name an existing column in `Snapshot Table.Field`. The generator connects the snapshot field to the referenced table. If a locator supplies the selection, its query includes the requested snapshot column.

## Default name resolution

Suppose `TradeLine.TradeId` references `Trade.Id`, and `TradeLine.ProductId` references `Product.Id`. In a table whose SQL name is `TradeLine`:

| Input | Resolved name |
| --- | --- |
| `TradeId ... -- Master` | Parent table `Trade`, from the declared foreign key |
| `ProductId ... -- Locator` | Locator `Product`, from the declared foreign key |
| `UnitOfMeasureId ... -- Lookup` with an FK to `UnitOfMeasure.Id` | Lookup `UnitOfMeasure`, from the declared foreign key |
| `TradeStatusId ... -- Enum` | Enum `TradeStatus`, by removing the `Id` suffix |
| `Module: Default` in a `CREATE TABLE Product` header | Module `Product` |
| `Code: PRD-XXXXXX` in a `Module: Products` block | Provider `Products`, from the module name |
| `Code ... -- Code` on table `Product` | Provider `Product` with pattern `XXXXXX` |

## Complete example

Paste this into the SQL editor, set the namespace to your application's namespace and select **Generate**. To generate the web forms, save the same SQL to a schema file and select the **Web** target in a settings file.

```sql
/*
Module: Equipment
AppModule: Assets
IsLookup
*/
CREATE TABLE Equipment (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,
    Code @NVARCHAR(32) @NOT_NULL, -- Code EQ-XXXXXX
    Name @NVARCHAR(96) @NOT_NULL,
    IsActive @BOOL DEFAULT 1 @NOT_NULL
);

/*
Module: Loan
AppModule: Assets
Code: Draft LOAN-YYYY-XXXXXX
FilterFields: Code, StartsAt
WebForm: Loans /Views/WebForms/Loans.cshtml
WebItemPage: /Views/WebForms/LoanItem.cshtml
Table: Loan
FieldGroups: Schedule
*/
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,
    Code @NVARCHAR(40) @NOT_NULL, -- [ReadOnlyUI]
    StartsAt @DATE_TIME @NOT_NULL, -- Group Schedule; TitleKey Starts At
    Notes @NBLOB_TEXT @NULL -- Memo
);

CREATE TABLE LoanLine (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,
    LoanId @NVARCHAR(40) @NOT_NULL, -- Master
    EquipmentId @NVARCHAR(40) @NOT_NULL, -- Locator Equipment
    EquipmentName @NVARCHAR(96) @NOT_NULL, -- Snapshot Equipment.Name; [ReadOnlyUI]
    FOREIGN KEY (LoanId) REFERENCES Loan(Id),
    FOREIGN KEY (EquipmentId) REFERENCES Equipment(Id)
);
```

This produces Equipment and Loan modules. LoanLine appears under Loan as a detail, and selecting equipment supplies the name snapshot. Equipment has a single code series. Loan has regular and draft series. The Web target adds a form named Loans for the Loan module and points its descriptor at the listed Razor views. The web host supplies those views.

For a second schema version, keep the first schema file and register its C# version as before. If the second SQL file defines a new table with a foreign key to Equipment, add the first file under **Reference SQL Files** for Project 2. RegBuilder can then resolve the foreign key and keeps Equipment in version 1.

## Reservation sample coverage

The [reservation sample](../RegBuilder.Sample/ReadMe.md) exercises 18 of the 25 supported entries in the module, table and field metadata tables. It uses four module entries, three table entries and all eleven field entries. This counts declarations present in the sample, with module-level and field-level `Code` counted separately. The complete example above also demonstrates custom web form and item view declarations.

## Draft declarations and compatibility

The following declarations are recorded for future work. The current generator has no output behavior for them.

| Draft syntax | Example | Intended behavior |
| --- | --- | --- |
| `DetailOrder: parent-table "=" detail-table { "," detail-table }` | `DetailOrder: Trade=TradeLine, TradeTax` | Order the direct details of a parent. |
| `NotUiVisible` | `NotUiVisible` in an internal detail table header | Hide the table in generated UI. |
| `IsSingleSelect` | `IsSingleSelect` on an inquiry table | Give the module one fixed list SELECT. |
| `NoFilters` | `NoFilters` on a short reference-list table | Disable list filters. |
| `NoCascadeDeletes` | `NoCascadeDeletes` on an audit table | Disable cascade deletes in generated metadata. |
| `NoGuidOids` | `NoGuidOids` on a table with an integer key | Disable GUID-based IDs in generated metadata. |

Compatibility with table-header `Master:`, `Correlation Lookup` and `Correlation Locator` remains undecided. RegBuilder derives creation order from foreign-key dependencies.

The [reservation sample](../RegBuilder.Sample/ReadMe.md) provides a larger working example with an external users table, an enum selector, snapshots and multiple resource lines.
