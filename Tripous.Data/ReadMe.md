# Tripous.Data

The Tripous data layer for schema versions, database providers, data modules and in-memory table trees.

The only Tripous project this library references is [Tripous](../Tripous/ReadMe.md). The system schema creates `SYS_LOG` even when the application uses no logging library.

## Code tour

- [Schema](Schema/) and [Registry](Registry/) define database versions and runtime descriptors.
- [DataModule.cs](DataModule.cs), [IDataModule.cs](IDataModule.cs) and [MemTable.cs](MemTable.cs) provide the data-entry runtime.
- [Db.cs](Db.cs) and [SqlProvider.cs](SqlProvider.cs) provide database configuration and provider behavior.
- [Json](Json/) contains data packets used by remote hosts and clients.
- [SysLogDataModule.cs](SysLogDataModule.cs) reads `SYS_LOG` and accepts a row callback for writes. Applications can use their own logger or the optional [database listener](../Tripous.Data.Logging/ReadMe.md).

Use [MiniCrm.Lib](../Samples/MiniCrm/MiniCrm.Lib/ReadMe.md) as a small example and [Tripous.Tests](../Tests/Tripous.Tests/ReadMe.md) for framework regression checks.

## SQLite foreign keys

The SQLite provider enables foreign keys when a connection string omits the option. This also applies to previously saved connections. Set `Foreign Keys=False` to disable enforcement for a connection. The provider leaves the saved settings unchanged.

## TableSet posting order

`Delete`, `Commit` and `CommitBatch` use the same table order for deletions. Updates and inserts run in ascending `Level`, preserving declaration order within each level. Default deletes reverse the entire sequence. With `NoCascadeDeletes`, deletes follow the ascending order instead. The order of rows inside each table is unchanged.

Declare a referenced table before any dependent table at the same level. In MiniCrm, `Contact` and `Activity` are both details of `Customer`. Since `Activity.ContactId` references `Contact.Id`, declare `Contact` first. The default delete order is then `Activity`, `Contact`, `Customer`. The framework does not inspect foreign keys or enable SQL `ON DELETE CASCADE`.

## Locator parameters

Declare each input on the locator. The last argument names a field. The default source is the edited row (`Row`).

```csharp
Locator.Source = @"
    select Id, CustomerId, FirstName, LastName
    from Contact
    where CustomerId = :CustomerId";
Locator.AddParameter("CustomerId", DataFieldType.String, "CustomerId");
```

When editing a detail, set `SourceScope` to `Master` to read a field from its immediate parent. For example, a payment settlement searches for invoices using the payment header.

```csharp
Locator.AddParameter("PartnerId", DataFieldType.String, "PersonId").SourceScope = LocatorSourceScope.Master;
Locator.AddParameter("CurrencyId", DataFieldType.String, "CurrencyId").SourceScope = LocatorSourceScope.Master;
```

The desktop editor and grid use `LocatorContext.FromRow` for each search and key resolution. The relation fields identify the parent, including temporary keys on new records. The editor checks the row, parent and captured values again before applying a result. Only the declared scalar values travel in `Locator.Execute`.

Missing, null or blank row inputs yield `NoResult`. A specialized locator can handle missing master values before the default SQL implementation returns `NoResult`. For example, MiniErp returns `InvalidRequest` for a search without a payment partner or currency but still resolves an existing invoice by key. The names `Row`, `DataRow`, `ConnectionName` and `TripousLocatorValue` are reserved.

## SELECT result columns

`SqlStore.Select`, `SelectTo` and list queries load column names, types and rows without inferring primary keys or uniqueness from the source tables. A join can repeat an identifier, a projection can omit part of a key, and `UNION ALL` can return identical rows. All of these rows belong in the result.

The reader adapter uses `MissingSchemaAction.Add`. Source constraints such as `NOT NULL` do not automatically carry over to new result columns. Constraints explicitly defined on a destination table still apply. Use an unconstrained destination to retain arbitrary duplicates. SQLite list queries retain their special handling for expressions whose type is unknown until values arrive.

## Concurrent string resources

When two localizers insert the same missing English key, the first committed value wins. After a duplicate key error, `SysStrResLocalizer` rolls back and reads the stored value in a new transaction before caching it. An explicit `ResourceTranslationService.Save` instead retries once to update the matching translation with the supplied text.

`SqlProvider.IsUniqueConstraintViolation` identifies duplicate keys using driver error codes. Both paths report the original error if the requested language and key are absent after rollback. Other database errors propagate normally. The recovery applies only to resource inserts. Existing caches in other processes still require invalidation.

## Integer Boolean fields

Tripous writes 0 and 1 for new Boolean values. Existing integer values keep their meaning. `Sys.ToBoolean` reads null, `DBNull.Value` and zero as false. Every nonzero integer, including `-1` and `2`, is true. This convention does not restrict the database to two values or rewrite existing rows.

Use `DataFieldType.Boolean` for a logical filter. `SelectDef.AddFilter(FieldDef)` also recognizes an integer marked with `FieldFlags.Boolean`. Both `DataModule` and `SelectView` use the following predicates for an active Boolean filter.

| Selection | SQL predicate |
| --- | --- |
| All | No predicate |
| True | `(IsActive is not null and IsActive <> 0)` |
| False | `(IsActive is null or IsActive = 0)` |

The formatter selects a fixed predicate without binding a numeric comparison value. An ordinary integer filter still uses a parameter and exact equality. Apply the same rules in handwritten SQL. To put all default rows first, use `order by case when IsDefault is not null and IsDefault <> 0 then 1 else 0 end desc, Name`.

## User profiles and sessions

For password login, the Web APIs use the `Authenticate` overload with an `Action<DbTransaction, AppUser>` callback. It runs after the guarded `LastLoginAt` update. Insert the session through that transaction so a concurrent password reset cannot finish revoking sessions between the update and the insert. Throwing from the callback rolls back both writes. The Web APIs protect and return tokens after commit because key storage can open its own database transaction.

`AppUserAccounts.Authenticate` records `LastLoginAt`. An explicit culture applies to the session. Choosing **Use profile language** reads the stored preference at sign-in. Editing the profile affects future sign-ins. The web samples and templates carry the resolved culture in the authentication cookie or protected session tokens across requests and token refresh. Older credentials without a culture use the stored preference until sign-in.

`SysAppUserDataModule` validates the JSON tree and copies only editable profile fields onto the current database row. Its updates exclude `UserName`, `LastLoginAt` and `PasswordChangedAt`. Local changes to those fields are rejected. Concurrent profile edits still use the last saved values.

`UserLevelId` stores exactly one level. The application users list and lookup share the same seven values. The IDs remain stable.

| Level | ID | Access |
| --- | ---: | --- |
| None | 0 | Unrestricted resources only |
| Guest | 1 | Guest |
| User | 2 | User and Guest |
| Admin | 4 | Admin, User and Guest |
| ClientApp | 8 | ClientApp |
| Service | 256 | Service |
| God | 4096 | All defined levels |

A requirement of `None` permits everyone, including callers without a user context. Commands, modules, forms, select views and configuration properties share `UserLevels.CanAccess`. The server enforces the requirement using its own user context. The `JsonDataModule.SecurityLevel` array contains one name or is empty for `None`.

Before upgrading, check accounts for combined or undefined IDs. For example, an account with ID 4100 cannot sign in or renew its session. Tripous rejects invalid levels without automatically changing stored data. Only first account setup can grant God. Profile edits cannot demote or deactivate that account.

Account creation, password changes and resets write `PasswordChangedAt` in UTC in the same statement as the password hash and salt. Existing null timestamps remain unknown until the next successful password assignment.

## Explicit detail fields

`MemTable.KeyFields` and `MasterFields` default to `Id`. A detail starts with an empty `DetailFields` array. Set `DetailField` even when the link is also the primary key. For composite relations, supply every column in the same order as `MasterFields`. Assigning the singular property changes only the first entry.

An inactive tree can be assembled in stages. Activation and `GetChildRows` require complete mappings. Before deleting descendants, `DeleteDetailRows` checks the entire subtree, including empty branches. An invalid mapping leaves every row untouched.

Each column may appear only once on its side of a composite relation. If any component is a string, both tables must agree on `Locale` and `CaseSensitive`. Activation copies these settings from the master. Reads and recursive deletes reject a mismatch without changing user filters. Set comparison options before activation. After a change, fully deactivate and reactivate the affected levels. Cycling the root alone can leave an independently active branch unchanged.

`CopyFrom` preserves nested activation counts. An active parent contributes one activation to each direct child, regardless of how many times the parent was activated.

Every detail descriptor needs a `DetailField`, for example `Orders.AddDetail("Lines", "Id", "OrderId")`. The JSON field keeps its name and defaults to an empty string. Update any hand-built descriptors or packets that relied on an inferred key.

## Detail ownership during commit

`TableSet.Commit` and `CommitBatch` use the same checks for local and reconstructed items. Every detail must have a unique key and an unambiguous parent. New rows may refer to a new parent through its temporary key. A deleted child may refer to a deleted parent. Active rows cannot refer to deleted parents.

Before posting detail changes, the transaction locks the stored rows needed to verify each path from the root to a changed row. This includes unchanged parents of new children. The stored link must match the submitted link. To move a row between parents, use a dedicated business operation. A missing row or mismatched link fails the current transaction, including any pending row version update. Earlier committed batch groups remain committed.

`SqlProvider.SelectRowsForUpdateSql` projects the key and required relation fields. The caller binds `Key0`, `Key1` and subsequent parameters. A commit checks up to 100 keys per query per table. SQLite uses its write transaction for locking. Other providers use their own locking clauses or hints. A competing writer may wait or receive a conflict.

Applications still need to authorize access to the root item. These checks cover item commits. They do not change list saves, direct SQL or the separate item deletion operation.

## Deleting an item

`TableSet.Delete(Id)` locks the current root and loads and deletes the tree in one transaction. It cannot detect changes made before the lock was acquired. `Delete(Id, ExpectedRowVersion)` also compares the stored GUID string with the version read by the caller. A mismatch returns `RowVersionConflict` and rolls back. A missing item returns `NotFound`.

The registered `ModuleDef` controls the policy enforced by `DataModule.Delete`, `DeleteAsync` and `JsonDelete`.

| RowVersionFieldName | RequireRowVersionOnDelete | Behavior |
| --- | --- | --- |
| Empty | false | Delete by ID. Supplying a version is an error. |
| Configured | false (default) | Compare a supplied version. An ID alone is accepted. |
| Configured | true | A version is required even for local calls. |
| Empty | true | Descriptor validation fails. |

Use the version from the row the user selected. Return the field under its registered name in each list query that supports versioned deletion. The column may be hidden. A failed comparison requires a refresh and a new decision. An explicit empty or malformed version is an error.

Both Start events now precede the load. Start/Before has no transaction. Start/After runs inside the transaction before the root lock. Post/Before sees the loaded rows marked for deletion. Missing items and version conflicts run the rollback events without Post or Commit. An error after a successful commit returns `AfterCommitFailed`.

All writers must coordinate on the root and update its version for detail changes. Independent SQL that modifies only a detail can bypass this protection.

## Batch preparation

For each item accepted by `BeforeFunc`, `DataModule.CommitBatch` ends pending edits, sets audit values, calls `CheckCanCommit(false)` and then calls `Committing(false)`. This lets modules validate the item and calculate values before persistence. Skipped iterations bypass these steps. The same preparation applies to `BatchInsert`.

If preparation fails, the table set attempts to roll back the active group. Earlier committed groups remain saved. Check `BatchCommitResult.Status`, `Exception` and `CommittedCount` before deciding how to recover.

## Batch insert sources

`DataModule.BatchInsert` clears the item tree when preparing each new item. Passing the item table or any of its details as the source raises `ArgumentException` before the batch starts, even for an empty table. Use an independent copy to import rows from that tree. List and stock tables outside the tree remain valid sources.

## JSON item packets

`JsonCommit` and `JsonGetRowDefaults` call `ValidateJsonItemTree` before restoring rows. The module name must match and every item table must appear exactly once, including empty details. Extra tables are rejected. Table order is immaterial. Names are compared case insensitively.

Each table needs a `Columns` array in server schema order, for example `[{"Name":"Id"},{"Name":"CustomerId"}]`. This order defines the positions in each row's `Data` array, including deleted rows. The server uses its own column types and expressions. A structural mismatch stops the commit before any rows are restored or saved.

For detail defaults, `JsonGetRowDefaults` selects the requested parent and checks `CanAddDetailLine` before creating a row, just like local `AddDetailAsync`. A refusal raises `InvalidOperationException`. Clients that create rows locally can skip the defaults request. Enforce mandatory business rules at save time in `CheckCanCommit` as well.

Deploy the updated TripousJS bundle first and refresh cached clients. Older Seven clients that omit `Columns` cannot commit to the updated server.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous.Data"
```
