namespace Notes.Data;

/// <summary>
/// Data module for Note records.
/// </summary>
public class NotesDataModule : DataModule
{
    // ● protected
    /// <summary>
    /// Initializes the pinned flag for a new note.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        DataRow Row = CurrentRow;
        // ● Tripous database booleans are integers. Write 0/1 and read any nonzero value as true.
        if (Sys.IsNull(Row["IsPinned"]))
            Row["IsPinned"] = 0;
    }
    /// <summary>
    /// Gives a new note the same creation and update timestamps.
    /// Copies the creation timestamp supplied by the base audit hook.
    /// </summary>
    protected override void SetAuditValues()
    {
        base.SetAuditValues();
        if (CurrentRow is DataRow Row && Row.RowState == DataRowState.Added)
            Row["UpdatedAt"] = Row["CreatedAt"];
    }
    /// <summary>
    /// Sets the update timestamp when an existing note is opened for editing.
    /// </summary>
    protected override void Edited(object RowId)
    {
        base.Edited(RowId);
        CurrentRow["UpdatedAt"] = DateTime.UtcNow;
    }
}
