namespace MiniErp.Lib;

/// <summary>
/// Maintains assets with a creation audit on each depreciation line.
/// </summary>
[TypeStore]
public sealed class AssetDataModule : DataModule
{
    /// <summary>
    /// Sets creation audit fields on new depreciation lines before saving.
    /// </summary>
    protected override void SetAuditValues()
    {
        base.SetAuditValues();
        DateTime Now = DateTime.UtcNow;
        foreach (DataRow Line in GetTable("AssetDepreciationLine").Rows)
        {
            if (Line.RowState == DataRowState.Added)
            {
                Line["CreatedAt"] = Now;
                Line["CreatedBy"] = CurrentUserId;
            }
        }
    }
}
