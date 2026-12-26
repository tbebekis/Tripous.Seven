namespace ToDo.Data;

/// <summary>
/// Maintains the completion rule for each task status.
/// </summary>
public class ToDoStatusDataModule : DataModule
{
    /// <summary>
    /// Starts a new status as unfinished.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        CurrentRow["IsDone"] = 0;
    }

    /// <summary>
    /// Protects completion timestamps of tasks already using this status.
    /// </summary>
    protected override void Committing(bool Reselect)
    {
        base.Committing(Reselect);
        DataRow Row = CurrentRow;
        if (Row?.RowState != DataRowState.Modified ||
            Sys.ToBoolean(Row["IsDone"]) == Sys.ToBoolean(Row["IsDone", DataRowVersion.Original]))
        {
            return;
        }

        object TaskId = Store.SelectResult("select Id from TodoTask where TodoStatusId = :Id", null,
            new SqlParams().Add("Id", Row["Id", DataRowVersion.Original]));
        if (!Sys.IsNull(TaskId))
        {
            throw new InvalidOperationException("Cannot change IsDone while tasks use this status.");
        }
    }
}
