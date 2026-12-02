namespace Tripous.RemoteOps;

/// <summary>
/// Prepares a new row using the registered module and the client's working item tree.
/// </summary>
[RemoteOperation("DataModule.GetRowDefaults")]
public class DataModuleGetRowDefaults : DataModuleRemoteOperation
{
    // ● protected
    /// <summary>
    /// Returns the prepared top or detail row as a table packet.
    /// </summary>
    protected override RemoteResponse ExecuteModule(RemoteRequest Request, DataModule Module)
    {
        string TableName = GetStringParam(Request, "TableName");
        string ParentId = GetStringParam(Request, "ParentId");
        JsonDataModule Packet = GetDataModulePacket(Request);
        RemoteResponse Response = new();
        Response["Table"] = Module.JsonGetRowDefaults(TableName, ParentId, Packet);
        return Response;
    }
}
