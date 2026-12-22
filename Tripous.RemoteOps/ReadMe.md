# Tripous.RemoteOps

Transport-neutral operation handling and request/response contracts for remote Tripous data entry.

## Code tour

[RemoteRequest.cs](RemoteRequest.cs) and [RemoteResponse.cs](RemoteResponse.cs) define the operation envelopes. [RemoteOperations.cs](RemoteOperations.cs) dispatches registered handlers. Data-module handlers cover initialization, list selection, edit, commit and delete, while locator and lookup handlers provide reference selection. See [MiniCrm.WebApi](../Samples/MiniCrm/MiniCrm.WebApi/ReadMe.md) for HTTP hosting and authentication.

## DataModule.Delete

Send `ModuleName`, `Id` and, when available, the selected row's GUID string as `ExpectedRowVersion`. The server uses the registered module policy. Omitting the version is allowed only when `RequireRowVersionOnDelete` is false. A version requires a configured `RowVersionFieldName`. Explicit null, blank or malformed values are rejected.

A stale version fails the request with `TableSetResultStatus` set to `RowVersionConflict`. An already absent item retains the successful `NotFound` response. See [the data layer](../Tripous.Data/ReadMe.md#deleting-an-item) for transaction events and locking.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous.RemoteOps"
```
