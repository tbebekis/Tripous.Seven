namespace MiniErp.RemoteOps;

/// <summary>
/// Supplies the shared MiniErp view and dashboard tables to authenticated clients.
/// </summary>
public sealed class ReadModelOperation : RemoteOperation
{
    // ● constants
    public const string SelectViewOperation = "SelectView.Execute";
    public const string DashboardOperation = "Dashboard.Load";

    // ● static public
    /// <summary>
    /// Registers the operations shared by the API and direct browser hosts.
    /// </summary>
    static public void Register()
    {
        RemoteOperations.Register(SelectViewOperation, typeof(ReadModelOperation));
        RemoteOperations.Register(DashboardOperation, typeof(ReadModelOperation));
    }

    // ● public
    /// <summary>
    /// Executes the registered query or loads the dashboard.
    /// </summary>
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        if (UserContext?.CurrentUser?.IsActive != true)
        {
            throw new UnauthorizedAccessException();
        }

        RemoteResponse Result = new();
        if (string.Equals(Request.OperationName, DashboardOperation, StringComparison.OrdinalIgnoreCase))
        {
            IReadOnlyList<DataTable> Tables = new AppDashboard().Load();
            try
            {
                Result["Tables"] = Tables.Select(Table => new JsonDataTable(Table)).ToArray();
            }
            finally
            {
                foreach (DataTable tbl in Tables)
                {
                    tbl.Dispose();
                }
            }

            return Result;
        }

        SelectViewDef View = DataRegistry.SelectViews.Get(GetStringParam(Request, "ViewName"));
        object Input = Request["Filters"];
        SelectView Instance = View.Create(UserContext);
        DataTable tblResult = Input switch
        {
            JsonElement { ValueKind: JsonValueKind.Object } Element => Instance.Execute(Element.Deserialize<Dictionary<string, string>>()),
            Dictionary<string, string> Values => Instance.Execute(Values),
            _ => Instance.ExecuteFiltered(JsonSelectFilters.From(Input)),
        };
        using (tblResult)
        {
            Result["Tables"] = new[] { new JsonDataTable(tblResult, Select: View.Select) };
        }

        return Result;
    }
}
