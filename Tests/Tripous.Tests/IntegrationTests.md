# Database integration tests

The full integration suite requires access to SQL Server, Oracle, PostgreSQL, MySQL and Firebird. Each database must be running and reachable from the test process, whether installed locally, running in a container or hosted remotely. SQLite runs in-process in the regular suite and needs no separate server.

The regular suite runs without external database credentials. [DatabaseIntegrationTests](DatabaseIntegrationTests.cs) runs a scalar query through `SqlStore` for each configured provider. [SystemSchemaIntegrationTests](SystemSchemaIntegrationTests.cs) uses separate connections for tests that create tables and write data.

## SELECT result rows

`SqlStoreTests.SelectPreservesRepeatedKeys` compares the ordered results of direct and repeated list queries for partial primary keys, composite unique constraints, joins and `UNION ALL`. It uses a temporary SQLite file by default. To test a server, set `TRIPOUS_SELECT_PROVIDER` to a `DbServerType` name and `TRIPOUS_SELECT_CONNECTION` to a test connection with permission to create and drop tables. Each case creates and drops two uniquely named tables.

```bash
dotnet test Tests/Tripous.Tests --filter FullyQualifiedName~SelectPreservesRepeatedKeys
```

## User levels

`UserLevelTests` checks seven list labels and lookup choices, access requirements, substring and exact filters, local and JSON profile updates and rejection of legacy combinations. The default uses a temporary SQLite file. Set `TRIPOUS_LEVEL_PROVIDER` to a `DbServerType` name and `TRIPOUS_LEVEL_CONNECTION` to a disposable database or test schema. The test creates and drops one uniquely named user table. Use `Pooling=False` on Firebird.

```bash
dotnet test Tests/Tripous.Tests --filter FullyQualifiedName~UserLevelTests
```

## Concurrent resource insertion

`ResourceConcurrencyTests` defaults to a temporary SQLite file. Set `TRIPOUS_RESOURCE_PROVIDER` to a `DbServerType` name and `TRIPOUS_RESOURCE_CONNECTION` to a disposable database or test schema. Use `Pooling=False` on Firebird. The test creates two uniquely named tables and a temporary unique index on the resource table. Dropping the tables removes the index.

On server databases the SQL trace callback runs a competing insert on a second connection after the first lookup has missed. SQLite uses parallel lookups because its immediate transactions serialize writers. The tests also check unrelated unique and foreign key failures and error logging.

```bash
dotnet test Tests/Tripous.Tests --filter FullyQualifiedName~ResourceConcurrencyTests
```

## Integer Boolean checks

`IntegerBooleanTests.CheckProvider` defaults to a temporary SQLite file. Set `TRIPOUS_BOOLEAN_PROVIDER` to a `DbServerType` name and `TRIPOUS_BOOLEAN_CONNECTION` to a connection string for a disposable database or test schema. The test creates three uniquely named tables, exercises filters, localization, account access and user level validation, and drops its tables afterwards. Use `Pooling=False` on Firebird to release metadata locks before cleanup.

```bash
dotnet test Tests/Tripous.Tests --filter FullyQualifiedName~IntegerBooleanTests
```

## Scalar connection checks

Each connection string enables one scalar check. A missing or blank variable skips that check. If a connection string is supplied, connection and SQL failures fail the test.

| Variable | Example with placeholder credentials |
| --- | --- |
| `TRIPOUS_TEST_MSSQL_CONNECTION_STRING` | `Server=127.0.0.1,1433;Database=TripousTest;User Id=tripous_test;Password=<password>;TrustServerCertificate=True;` |
| `TRIPOUS_TEST_ORACLE_CONNECTION_STRING` | `Data Source=127.0.0.1:1521/FREEPDB1;User Id=tripous_test;Password=<password>;` |
| `TRIPOUS_TEST_POSTGRESQL_CONNECTION_STRING` | `Host=127.0.0.1;Port=5432;Database=tripous_test;Username=tripous_test;Password=<password>;` |
| `TRIPOUS_TEST_MYSQL_CONNECTION_STRING` | `Server=127.0.0.1;Port=3306;Database=tripous_test;User Id=tripous_test;Password=<password>;` |
| `TRIPOUS_TEST_FIREBIRD_CONNECTION_STRING` | `DataSource=127.0.0.1;Port=3050;Database=tripous_test;User=tripous_test;Password=<password>;` |

The SQL Server example assumes a local development certificate. Use a dedicated test database or schema.

## System schema and database logging

These tests install and replay the system schema, then use [Tripous.Data.Logging](../../Tripous.Data.Logging/ReadMe.md) to write a log entry. They verify the entry through a filtered data module and a select view.

By default each test creates and removes its own SQLite file. To test a server, set `TRIPOUS_SCHEMA_PROVIDER` to `MsSql`, `PostgreSql`, `MySql`, `Firebird` or `Oracle`. Supply three distinct connection strings, each pointing to a fresh, empty, disposable database or schema.

| Variable | Application key default |
| --- | --- |
| `TRIPOUS_SCHEMA_STRING` | `String` |
| `TRIPOUS_SCHEMA_INTEGER` | `Integer` |
| `TRIPOUS_SCHEMA_INT64` | `Int64` |

The tests leave server tables and data in place. Discard the three targets after the run. Use fresh targets for each rerun, including after a failure.

## Run from Bash

Paste the complete connection string when prompted. Bash hides the input and keeps it out of command history. Repeat for each provider you want to enable, using the corresponding variable from the table.

```bash
read -r -s -p 'Oracle test connection string: ' TRIPOUS_TEST_ORACLE_CONNECTION_STRING
printf '\n'
export TRIPOUS_TEST_ORACLE_CONNECTION_STRING
```

Run from the same shell in the repository root.

```bash
# Regular suite and any configured integration tests
dotnet test Tests/Tripous.Tests/Tripous.Tests.csproj

# Regular suite only
dotnet test Tests/Tripous.Tests/Tripous.Tests.csproj --filter 'Category!=Integration'

# Integration tests only
dotnet test Tests/Tripous.Tests/Tripous.Tests.csproj --filter 'Category=Integration'

# System schema and logging only
dotnet test Tests/Tripous.Tests/Tripous.Tests.csproj --filter 'FullyQualifiedName~SystemSchemaIntegrationTests'
```

Clear variables you set when you finish. In CI, inject credentials from the secret store. A run with all five scalar checks enabled can still use SQLite for the schema tests. Run the schema tests separately for each server provider.
