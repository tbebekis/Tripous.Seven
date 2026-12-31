namespace MiniErp.RemoteOps;

/// <summary>
/// Posts a saved MiniErp draft through its document module.
/// </summary>
[RemoteOperation("Document.Post")]
public sealed class DocumentPostOperation : DataModuleRemoteOperation
{
    /// <summary>
    /// Loads the persisted draft and returns its identity and final number after posting.
    /// </summary>
    protected override RemoteResponse ExecuteModule(RemoteRequest Request, DataModule Module)
    {
        if (Module is not DocumentDataModule Document)
        {
            throw new InvalidOperationException("The selected module does not support document posting.");
        }

        string Id = GetStringParam(Request, "Id");
        ArgumentException.ThrowIfNullOrWhiteSpace(Id);
        if (!Document.Edit(Id))
        {
            throw new KeyNotFoundException($"Document '{Id}' was not found in module '{Module.Name}'.");
        }

        string Code = Document.Post();
        RemoteResponse Result = new();
        Result["Id"] = Id;
        Result["Code"] = Code;
        return Result;
    }
}
