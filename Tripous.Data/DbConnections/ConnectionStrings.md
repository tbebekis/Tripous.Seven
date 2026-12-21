# Connection strings in Tripous.Seven

**Status** The C# implementation supports all six adapters. Java shares the input rules and verification scenarios described here. The JDBC implementation is separate.

## One connection, several spellings

Set `DbServerType` to select the database adapter. Use the standard Tripous keys, the driver's native keys, or a mixture of both. The adapter interprets each key independently. No format switch or syntax detection is required.

For PostgreSQL, each of these lines describes the same connection.

```text
Server=localhost;Port=5432;Database=Customers;UserId=teo;
Host=localhost;Port=5432;Database=Customers;Username=teo;
Data Source=localhost;Port=5432;Database=Customers;UID=teo;
```

All three produce the equivalent of this native C# connection string.

```text
Host=localhost;Port=5432;Database=Customers;Username=teo;
```

**Compatibility note for existing applications.** Rejecting conflicting repetitions is an intentional change. Earlier builders could silently collapse repeated keys. Conversion will now fail if the values disagree, including for additional driver options. Keep only the intended value. Loading the original text from JSON remains possible even when conversion would fail. Include this change in the release notes.

## Writing a Tripous connection string

Use the adapter to create portable text or to write an edited list of logical properties.

```csharp
DbConAdapter Adapter = SqlProviders.PostgreSql.ConnectionStringAdapter;
string Text = Adapter.CreateConnectionString("localhost", "Sales", "teo", "a;b=c");
// Server=localhost;Database=Sales;UserId=teo;Password="a;b=c";

List<DbConProp> Props = Adapter.Parse(Text);
Props.SetValue(DbConPropType.Database, "Archive");
string Edited = Adapter.ToConnectionString(Props);
string Native = Adapter.ToNativeConnectionString(Edited);
```

| C# method | Output |
| --- | --- |
| `Adapter.Parse(text)` | Ordered logical properties |
| `Adapter.ToConnectionString(props)` | Tripous text from existing properties |
| `Adapter.CreateConnectionString(server, database, userName, password)` | Tripous text for a new connection |
| `Adapter.Construct(props)` | Native ADO.NET text from logical properties |
| `Adapter.ToNativeConnectionString(text)` | Native ADO.NET text from standard, native or mixed input |
| `Provider.CreateConnectionString(server, database, userName, password)` | Native ADO.NET text in C#. The Java provider delegates to its adapter and returns Tripous text. |

`ToConnectionString` preserves logical order and never edits the supplied list. It applies the parser's alias and repetition rules to a fresh list. It omits null values, writes an empty string as `Key=;` and adds no defaults. Unknown keys keep their first spelling. An equals sign in a keyword is doubled. Each option ends with a semicolon.

The shared writer surrounds values containing whitespace, controls, quotes, semicolons or equals signs with double quotes and doubles embedded double quotes. It rejects embedded NUL characters and malformed additional keywords. Treat the result as sensitive because it can contain credentials.

### Creation rules

- SQLite requires a database path and accepts an optional password. It ignores server and user name.
- Firebird adds `Charset=UTF8` and MySQL adds `Charset=utf8mb4` only when creating a new connection.
- SQL Server splits a numeric port from the endpoint. C# retains the `tcp:` prefix for ADO.NET.
- Oracle accepts a host and service, or a full source in the server argument with a null database. Simple Easy Connect addresses become separate logical properties. Opaque aliases and descriptors retain the `Data Source` keyword so later native conversion can detect unverifiable overlaps.

These helpers are opt-in. They do not rewrite saved settings, change editor output or update the native cache.

## What gets stored and what reaches the driver

[DbConnectionInfo](DbConnectionInfo.cs) owns the original text and the cached conversion. [DbConAdapter](DbConAdapter.cs) translates the text for the selected database. [SqlProvider](../SqlProvider.cs) handles runtime normalization and database access.

```text
DbConnectionInfo.ConnectionString       original text, persisted in JSON
              |
              v
DbConAdapter.ToNativeConnectionString   selected by DbServerType
              |
              v
DbConnectionInfo.NativeConnectionString cached, excluded from JSON
              |
              v
SqlProvider.NormalizeConnectionString   runtime processing
              |
              v
DbConnection
```

Preserve the exact value of `ConnectionString`, including spelling, order, whitespace and quoting. Reading, testing or opening a connection must leave it untouched. A JSON save and reload must recover the same string value without a schema change.

In C#, the implementation exposes `NativeConnectionString` as a read-only property marked with `[JsonIgnore]`. Its value is the result of calling the selected adapter's `ToNativeConnectionString(ConnectionString)`. That method combines `Parse` and `Construct`. The existing adapter owns both operations. No separate `DbConnectionString` class is needed.

### Cache lifetime

Keep the cache on each `DbConnectionInfo` instance. Use `null` to mean that no successful conversion is available.

| Operation | Expected behavior |
| --- | --- |
| Construct or deserialize an instance | Leave the cache empty. Property assignment order is immaterial. |
| Read the native value for the first time | Convert the current text with the current adapter and cache the result. |
| Read it again | Return the cached result. |
| Assign the same text or server type | Keep the cached result. |
| Change either input | Invalidate immediately and convert on the next read. |
| Conversion fails | Propagate the error and leave the cache empty. |

Compare the original text using `StringComparison.Ordinal`. Even a case-only password change must invalidate the cache. Synchronize reads, input changes and cache publication so a concurrent conversion cannot publish a stale result after either input changes.

Cache the adapter output **before** provider normalization. For example, a SQLite path containing `[Data]` must retain the placeholder in the cache. The provider resolves it in the runtime environment.

## Adapter definitions

The standard names come from [DbConPropType](DbConPropType.cs). Each adapter declares the subset it supports.

| Purpose | Standard keys |
| --- | --- |
| Destination | `Server`, `Port`, `Database` |
| Authentication | `UserId`, `Password`, `IntegratedSecurity` |
| Transport and encoding | `TrustServerCertificate`, `SslMode`, `Charset` |

`Other` is an internal category for additional driver options. It is not a standard connection parameter.

[DbConPropDef](DbConPropDef.cs) defines the accepted names. It includes an optional `NativeKey` for direct mappings. A PostgreSQL definition might look like this.

```csharp
new DbConPropDef
{
    PropType = DbConPropType.Server,
    NativeKey = "Host",
    Aliases = ["DataSource", "Data Source"],
    Label = "Host",
    IsRequired = true
}
```

This definition accepts `Server` from the enum, `Host` from the native key, and both aliases. The label is for display only. When `NativeKey` is absent, the standard name and aliases still apply. The adapter must account for the property when composing output, for example by embedding the port in a server address.

Build the definitions and keyword lookup once per adapter. [DbConAdapters](DbConAdapters.cs) already holds one instance per server type. Keep the definitions and lookup stable after initialization so cached conversions remain valid.

- Match names case-insensitively and independently of the current culture. In C#, use `StringComparer.OrdinalIgnoreCase`.
- Register the standard name, each nonempty native key and every alias. Repeating a name for the same property is harmless.
- If different properties in one adapter claim the same name, fail initialization. Identify the adapter, the keyword and both properties.
- Keep keyword ownership local to the adapter. For example, SQLite treats `Data Source` as a database path. PostgreSQL can treat it as a server.
- Remove parallel keyword lists from methods such as `ReadServer()` and `ReadDatabase()`. For a composite input, register one owner for the key and let the adapter extract its components.

### C# mapping examples

The C# regression tests compare standard, mixed and native input using each installed driver’s connection string builder. This verifies the settings without contacting a server.

| Adapter | Standard input | Representative native output |
| --- | --- | --- |
| [SQLite](SqliteConAdapter.cs) | `Database=/data/Customers.db` | `Data Source=/data/Customers.db` |
| [SQL Server](MsSqlConAdapter.cs) | `Server=db1;Port=1433;Database=Customers` | `Data Source=db1,1433;Initial Catalog=Customers` |
| [PostgreSQL](PostgreSqlConAdapter.cs) | `Server=db1;UserId=teo` | `Host=db1;Username=teo` |
| [MySQL](MySqlConAdapter.cs) | `Server=db1;UserId=teo` | `Server=db1;Uid=teo` |
| [Firebird](FirebirdConAdapter.cs) | `Server=db1;UserId=teo;Charset=UTF8` | `DataSource=db1;User=teo;Charset=UTF8` |
| [Oracle](OracleConAdapter.cs) | `Server=db1;Port=1521;Database=Customers` | `Data Source=//db1:1521/Customers` |

### Accepted C# keywords

The following table lists the built-in mappings. Each adapter accepts the logical name as well as the native key and aliases in its definition. A blank native key on a component means that the component is written as part of another value.

| Adapter | Standard key to native key | Additional input aliases |
| --- | --- | --- |
| SQLite | `Database` → `Data Source` | `DataSource`, `Filename` |
| SQL Server | `Server` and `Port` → `Data Source`, `Database` → `Initial Catalog` | `DataSource`, `Address`, `Addr`, `Network Address` for the server |
| MySQL | `Server` → `Server`, `UserId` → `Uid` | `Host`, `DataSource`, `Data Source`, `Address`, `Addr`, `Network Address` for the server |
| PostgreSQL | `Server` → `Host`, `UserId` → `Username`, `SslMode` → `SSL Mode`, `TrustServerCertificate` → `Trust Server Certificate` | `DataSource`, `Data Source` for the server |
| Firebird | `Server` → `DataSource`, `UserId` → `User` | `Data Source`, `Host` for the server |
| Oracle | `Server`, `Port` and `Database` → `Data Source` | `Host` for the server, `DataSource` for the composite value |

All adapters accept `Pwd` for `Password`. Server adapters recognize `User Id`, `UID`, `User` and `Username`. SQL Server and Oracle emit `User Id` and recognize `Trusted_Connection` for `Integrated Security`. MySQL, PostgreSQL and Firebird also accept `Initial Catalog` for `Database`. MySQL and Firebird accept `Character Set` for `Charset`. The linked classes are the authoritative lists. An adapter accepting a keyword does not imply the installed driver supports every option or value.

**Custom C# adapters** Pass the definitions to the base constructor. The previous per-property read and write overrides have been replaced by `ReadOption` and `NativeValue`. The public `PropDefs` property returns copies for editors. Changes to those copies cannot alter the shared lookup.

Simple mappings belong in the definitions. Keep provider-specific parsing and composition in the adapter when one native value represents several logical properties.

## Parsing and conflict resolution

Read the input as an **ordered sequence of key and value pairs**. Preserve every occurrence and the spelling of each key until conflicts have been checked. Passing the entire input through a dictionary or a `DbConnectionStringBuilder` first can discard the very repetitions we need to detect.

Parse quoted values, escaped quotes, empty values, significant whitespace and Unicode. A semicolon or equals sign inside a quoted value is data. For example, `Password="abc;123=x"` supplies one password. Apply the driver's quoting rules when constructing the output so the decoded value survives the round trip.

### Known and additional options

For a known key, resolve the logical property using the selected adapter's definitions. For an unknown key, create a [DbConProp](DbConProp.cs) with `PropType = Other`, the original `Keyword` and the decoded value. Forward it to the driver even if another adapter recognizes that name.

For example, the SQLite adapter forwards `TrustServerCertificate=true` as an additional option. The driver may reject it. Do not search other adapters for a match.

`IsValid(DbConPropType)` reports which logical properties an adapter supports. Editors can use `IsRequired`, `DefaultValue` and `ValidValues`. Parsing must neither inject defaults nor enforce editor requirements. Values remain strings. The caller is responsible for driver-specific options, value types and units. Tripous does not convert seconds to milliseconds.

### Repeated keys and aliases

Group known keys by logical property after expanding any recognized composite values. Group additional options by their original keyword, ignoring case. Distinct unknown keywords remain independent.

Compare decoded values exactly, including case and significant whitespace. Remove only syntactic quoting and escaping. Do not normalize numbers, booleans or case before comparison.

- Equal values produce one output entry. For `Other`, retain the first spelling of the keyword.
- Different values cause an exception. Identify the conflicting keys without exposing values or the complete connection string. Apply the same protection to parsing errors and additional options.

| Input | Expected result |
| --- | --- |
| `Server=db1;Host="db1"` on PostgreSQL | One logical server |
| `Server=db1;Host=db2` on PostgreSQL | Reject conflicting aliases |
| `Server=db1;Server=db2` | Reject conflicting repetitions |
| `ApplicationName=One;applicationname=One` as `Other` | Emit `ApplicationName=One` once |
| `ApplicationName=One;ApplicationName=Two` as `Other` | Reject conflicting values |
| `ApplicationName=One;ApplicationName=one` as `Other` | Reject the case difference |

### Composite and opaque values

Read existing native strings as well as standard input. If a composite value supplies a component that is also given separately, apply the same agreement rule regardless of input order.

| Input | Expected result |
| --- | --- |
| SQL Server `Data Source=db1,1433;Port=1433` | Emit the port once in `Data Source` |
| SQL Server `Data Source=db1,1433;Port=1444` | Reject conflicting ports |
| Oracle `Data Source=SALES_ALIAS;UserId=teo` | Preserve the TNS alias and map the independent user key |
| Oracle `Data Source=SALES_ALIAS;Port=1521` | Reject if the adapter cannot verify the port |

Preserve an opaque native value, including a full Oracle descriptor, when the other keys are independent. If an overlapping parameter is supplied and the adapter cannot establish agreement, reject the combination with a clear error. Never silently discard a parameter.

## C# integration and compatibility

Overloads taking `DbConnectionInfo` use `NativeConnectionString`. Existing overloads taking a raw `string` continue to expect native input. Convert once at the boundary wherever possible.

Audit callers that extract `ConnectionString` before invoking a native builder or provider. Cover connection tests, opening, server version lookup, database existence and creation, and transaction startup. Some provider methods wrap a native string in a new `DbConnectionInfo`. Reprocessing valid native output must preserve its meaning.

Keep conversion inside the relevant error handling boundary. In particular, `CanConnect(info, false)` must return `false` on conversion failure. With `ThrowIfNot` enabled, propagate the error without revealing credentials.

### Connection editors

Keep native output for explicitly edited connections in the first release. Opening or cancelling an editor must preserve the original text. Read all three input styles, retain additional options without dedicated controls, and avoid silently adding defaults to existing settings. Mask sensitive values in previews and diagnostics.

Check existing SQLite configurations in Notes, ToDo, MiniCrm and MiniErp. Preserve options such as `Foreign Keys`. Pay particular attention to code that passes stored text directly to a native SQLite builder.

## Java implementation

Share the input grammar, logical key definitions and conflict rules. The Java adapter produces a JDBC URL and connection properties. Acceptance of a complete JDBC URL as input remains an open decision.

Apply the same cache lifetime rules to the complete conversion result. If the result includes mutable JDBC properties, prevent callers from modifying the cached state through a returned reference.

**The same input does not guarantee identical driver behavior.** Authentication, TLS settings, extra options and units may differ. Shared tests should compare the intended logical properties and each driver's expected output.

## Implementation and verification

1. Inventory native keys and aliases for each driver. Record existing C# behavior and prepare shared input cases before changing the parser.
2. Implement the definition lookup, ordered parsing and native composition. Exercise each of the six adapters with standard, native and mixed input.
3. Add the cache and integrate the provider overloads. Audit direct builder calls and editors.
4. Run regression tests and start the demos and samples with existing settings. Publish the verified per-driver key tables, composite examples and compatibility note.
5. Apply the same scenarios to Java. Record live database results separately from parser and builder checks.

### Release checklist

- [ ] Existing JSON loads without conversion. Saving after native access preserves the original text and omits the native property.
- [ ] Repeated reads convert once. Identical assignments retain the cache. Changes to either input invalidate it, including a case-only password change.
- [ ] A failed conversion can be corrected and retried. Concurrent readers and writers cannot leave a stale cached result.
- [ ] Conflicting definitions fail initialization. A logical property without a native key can participate in composite output.
- [ ] Every repetition and composite example above passes, including reversed input order. Exceptions reveal no values.
- [ ] Empty values, quoted whitespace, Greek text, escaped quotes, `=` and `;` survive a round trip in paths and passwords.
- [ ] Repeated native conversion preserves meaning. Additional options retain their first keyword spelling and survive editor changes.
- [ ] SQLite placeholders remain unresolved in the cache. Provider normalization resolves them at runtime.
- [ ] Both error modes of `CanConnect` work. Database creation, opening and transaction startup consume the expected native settings.
- [ ] Existing demos and samples start without a configuration migration. Test reports distinguish live connections from offline checks.
