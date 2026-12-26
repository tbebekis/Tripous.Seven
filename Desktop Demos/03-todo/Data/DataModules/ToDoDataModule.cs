using System.Globalization;

namespace ToDo.Data;

/// <summary>
/// Data module for TodoTask records.
/// </summary>
public class ToDoDataModule : DataModule
{
    // ● protected
    /// <summary>
    /// Initializes the status and priority of a new task.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        DataRow Row = CurrentRow;
        if (Sys.IsNull(Row["TodoStatusId"]))
            Row["TodoStatusId"] = 1;
        if (Sys.IsNull(Row["Priority"]))
            Row["Priority"] = Convert.ToInt32(Config.GetValue("ToDo.DefaultPriority", UserContext, Store), CultureInfo.InvariantCulture);
    }
    /// <summary>
    /// Uses the same creation and update timestamps for a new task.
    /// </summary>
    protected override void SetAuditValues()
    {
        base.SetAuditValues();
        if (CurrentRow is DataRow Row && Row.RowState == DataRowState.Added)
            Row["UpdatedAt"] = Row["CreatedAt"];
    }
    /// <summary>
    /// Updates the timestamps for a changed task and records or clears its completion time.
    /// </summary>
    protected override void Committing(bool Reselect)
    {
        base.Committing(Reselect);
        if (CurrentRow is not DataRow Row || Row.RowState is not (DataRowState.Added or DataRowState.Modified))
            return;

        if (Row.RowState == DataRowState.Modified)
            Row["UpdatedAt"] = DateTime.UtcNow;

        object IsDone = Store.SelectResult("select IsDone from TodoStatus where Id = :Id", null,
            new SqlParams().Add("Id", Row["TodoStatusId"]));
        if (Sys.IsNull(IsDone))
        {
            throw new InvalidOperationException("Select an existing task status.");
        }

        if (!Sys.ToBoolean(IsDone))
        {
            Row["CompletedAt"] = DBNull.Value;
        }
        else if (Sys.IsNull(Row["CompletedAt"]))
        {
            Row["CompletedAt"] = Row["UpdatedAt"];
        }
    }
}
