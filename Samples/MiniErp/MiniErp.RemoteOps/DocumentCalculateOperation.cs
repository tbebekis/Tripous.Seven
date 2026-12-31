namespace MiniErp.RemoteOps;

/// <summary>
/// Recalculates an unsaved MiniErp document packet.
/// </summary>
[RemoteOperation("Document.Calculate")]
public sealed class DocumentCalculateOperation : DataModuleRemoteOperation
{
    /// <summary>
    /// Returns the recalculated working draft without persisting it.
    /// </summary>
    protected override RemoteResponse ExecuteModule(RemoteRequest Request, DataModule Module)
    {
        if (Module is not DocumentDataModule Document)
        {
            throw new InvalidOperationException("The selected module does not support document calculation.");
        }

        return CreateDataModuleResponse(Document.JsonCalculate(GetDataModulePacket(Request),
            GetStringParam(Request, "TableName"), GetStringParam(Request, "FieldName"), GetStringParam(Request, "RowKey")));
    }
}
