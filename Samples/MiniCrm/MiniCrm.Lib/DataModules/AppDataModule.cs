namespace MiniCrm.Lib;

/// <summary>
/// Shared <see cref="DataModule"/> implementation that applies
/// application-specific defaults to new records.
/// </summary>
public class AppDataModule : DataModule
{
    // ● protected
    /// <summary>
    /// Applies the CRM defaults when a record is created in its own module.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        SetDefaultValues(ItemTable, CurrentRow);
    }
    /// <summary>
    /// Sets default values for CRM rows.
    /// </summary>
    /// <param name="Table">The table.</param>
    /// <param name="Row">The data row.</param>
    protected override void SetDefaultValues(MemTable Table, DataRow Row)
    {
        base.SetDefaultValues(Table, Row);

        if (Table.TableName == "Customer")
        {
            if (Sys.IsNull(Row["IsActive"]))
                Row["IsActive"] = 1;
            if (Sys.IsNull(Row["CreatedAt"]))
                Row["CreatedAt"] = DateTime.Now;
            Row["UpdatedAt"] = DateTime.Now;
        }
        else if (Table.TableName == "Contact")
        {
            if (Sys.IsNull(Row["IsPrimaryContact"]))
                Row["IsPrimaryContact"] = 0;
        }
        else if (Table.TableName == "Activity")
        {
            if (Sys.IsNull(Row["ActivityDate"]))
                Row["ActivityDate"] = DateTime.Now;
            if (Sys.IsNull(Row["ActivityTypeId"]))
                Row["ActivityTypeId"] = Convert.ToInt32(Config.GetValue("MiniCrm.DefaultActivityTypeId", UserContext, Store), CultureInfo.InvariantCulture);
            if (Sys.IsNull(Row["IsClosed"]))
                Row["IsClosed"] = 0;
        }
    }
}
