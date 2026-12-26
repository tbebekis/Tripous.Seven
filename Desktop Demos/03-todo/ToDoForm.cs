namespace ToDo;

/// <summary>
/// Applies the configured task visibility when the list opens.
/// </summary>
public class ToDoForm : DataForm
{
    /// <summary>
    /// Initializes the editable completion filter without modifying the shared definitions.
    /// </summary>
    protected override SqlFilterDefs GetSavedFilterValues(SelectDef SelectDef, SqlFilterDefs FilterDefs)
    {
        SqlFilterDefs Filters = new();
        foreach (SqlFilterDef Filter in base.GetSavedFilterValues(SelectDef, FilterDefs))
        {
            Filters.Add((SqlFilterDef)Filter.Clone());
        }

        bool ShowCompleted = Sys.ToBoolean(Config.GetValue("ToDo.ShowCompletedTasks", Module.UserContext, Module.Store));
        Filters.Find("IsDone").Value = ShowCompleted ? null : 0;
        return Filters;
    }
}
