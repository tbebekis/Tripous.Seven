# Tripous.RemoteOps

Transport-neutral operation handling and request/response contracts for remote Tripous data entry.

## Code tour

[RemoteRequest.cs](RemoteRequest.cs) and [RemoteResponse.cs](RemoteResponse.cs) define the operation envelopes. [RemoteOperations.cs](RemoteOperations.cs) dispatches registered handlers. Data-module handlers cover initialization, list selection, edit, commit and delete, while locator and lookup handlers provide reference selection. See [MiniCrm.WebApi](../Samples/MiniCrm/MiniCrm.WebApi/ReadMe.md) for HTTP hosting and authentication.

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tripous.RemoteOps"
```
