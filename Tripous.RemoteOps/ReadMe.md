# Tripous.RemoteOps

Transport-neutral operation handling and request/response contracts for remote Tripous data entry.

## Code tour

[RemoteRequest.cs](RemoteRequest.cs) and [RemoteResponse.cs](RemoteResponse.cs) define the operation envelopes. [RemoteOperations.cs](RemoteOperations.cs) dispatches registered handlers. Data-module handlers cover initialization, list selection, edit, commit and delete, while locator and lookup handlers provide reference selection. See [MiniCrm.WebApi](../Samples/MiniCrm/MiniCrm.WebApi/ReadMe.md) for HTTP hosting and authentication.

## Locator.Execute

Use `LocatorExecute.SetSearchParams` with a request built from the current row. The optional `Parameters` object contains only declared scalar values. For example, MiniCrm sends `{"Parameters":{"CustomerId":"CUST-001"}}` alongside the module and reference field. The server resolves the registered locator, checks names and types, and supplies the module connection. Unknown or duplicate names and nested values are rejected. Missing row inputs yield `NoResult`. These values filter the query and do not establish user permissions.

For a detail locator, `Locator.GetInfo` can specify `SourceScope` as `Master`. The client reads that field from the immediate parent. The wire format stays the same, for example `{"Parameters":{"PartnerId":"C-1","CurrencyId":"EUR"}}`. The authorized source module is available as `LocatorContext.SourceModule` on the server. MiniErp derives the trade type and direction from that module. The client cannot supply SQL switches. A missing partner or currency yields `InvalidRequest` during browsing. A key reload can still display a paid invoice.

## DataModule.Delete

Send `ModuleName`, `Id` and, when available, the selected row's GUID string as `ExpectedRowVersion`. The server uses the registered module policy. Omitting the version is allowed only when `RequireRowVersionOnDelete` is false. A version requires a configured `RowVersionFieldName`. Explicit null, blank or malformed values are rejected.

A stale version fails the request with `TableSetResultStatus` set to `RowVersionConflict`. An already absent item retains the successful `NotFound` response. See [the data layer](../Tripous.Data/ReadMe.md#deleting-an-item) for transaction events and locking.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous.RemoteOps"
```
