# MiniErp.RemoteOps

[MiniErp.WebApp](../MiniErp.WebApp/ReadMe.md) and [MiniErp.WebApi](../MiniErp.WebApi/ReadMe.md) use the same handlers for five operations. Both hosts call [MiniErpRemoteOps.Initialize()](MiniErpRemoteOps.cs) after `Tripous.RemoteOps.RemOp.Initialize()`. Repeated calls leave the registrations unchanged.

| Operation | Handler | Result |
| --- | --- | --- |
| `Document.Calculate` | [DocumentCalculateOperation](DocumentCalculateOperation.cs) | Recalculated draft without saving |
| `Document.Post` | [DocumentPostOperation](DocumentPostOperation.cs) | Posted document ID and final number |
| `Document.Transform` | [DocumentTransformOperation](DocumentTransformOperation.cs) | New unsaved target draft |
| `SelectView.Execute` | [ReadModelOperation](ReadModelOperation.cs) | Query result table |
| `Dashboard.Load` | [ReadModelOperation](ReadModelOperation.cs) | Dashboard tables |

[MiniErp.Lib](../MiniErp.Lib/ReadMe.md) implements the business rules. [Tripous.RemoteOps](../../../Tripous.RemoteOps/RemoteOperations.cs) dispatches requests with the current user context.

The direct WebApp checks form access and calls the handlers in process. WebRemApp forwards requests to WebApi. Both browser hosts render the returned tables as HTML. Operation names and packet formats are unchanged.

Code referencing these four C# types directly must reference `MiniErp.RemoteOps.csproj` and import `MiniErp.RemoteOps` in place of `MiniErp.WebApi` for those types.
