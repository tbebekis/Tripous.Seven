namespace MiniErp.Lib;

/// <summary>
/// Maintains supplier defaults and resolves purchasing prices from product supplier costs.
/// </summary>
public abstract class PurchaseDataModule : TradeDataModule
{
    /// <summary>
    /// Chooses the active main warehouse on new purchase documents.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        CurrentRow["WarehouseId"] = Store.SelectResult(@"
select Id from Warehouse where CompanyId = :CompanyId and WarehouseTypeId = :Kind and IsActive = 1 order by Code",
            DBNull.Value, new SqlParams().Add("CompanyId", SystemSchema.DefaultCompanyId).Add("Kind", (int)WarehouseType.Main));
    }

    /// <summary>
    /// Loads purchase prices on supplier and product changes while preserving transformed prices.
    /// </summary>
    protected override void ColumnChanged(MemTable Table, DataColumnChangeEventArgs Args)
    {
        base.ColumnChanged(Table, Args);
        if (State is not (DataMode.Insert or DataMode.Edit) || Args.Row.RowState is DataRowState.Detached or DataRowState.Deleted)
        {
            return;
        }
        if (Table == ItemTable && Args.Column.ColumnName == "PersonId")
        {
            foreach (DataRow Line in GetTable("TradeLine").Rows.Cast<DataRow>().Where(Row => Row.RowState != DataRowState.Deleted))
            {
                SetPurchasePrice(Line);
            }
        }
        if (Table.TableName == "TradeLine" && Args.Column.ColumnName == "ProductId")
        {
            SetPurchasePrice(Args.Row);
        }
    }

    /// <summary>
    /// Resolves the price of newly populated purchase lines.
    /// </summary>
    protected override void NewRowAdded(MemTable Table, DataTableNewRowEventArgs Args)
    {
        base.NewRowAdded(Table, Args);
        if (Table.TableName == "TradeLine" && State is DataMode.Insert or DataMode.Edit &&
            !Args.Row.IsNull("ProductId") && (Args.Row.IsNull("UnitPrice") || Args.Row.Field<decimal>("UnitPrice") == 0m))
        {
            SetPurchasePrice(Args.Row);
        }
    }

    /// <summary>
    /// Prefers the selected supplier's active cost and falls back to the product's default supplier.
    /// </summary>
    void SetPurchasePrice(DataRow Line)
    {
        if (!Line.IsNull("SourceTradeLineId") || Line.IsNull("ProductId"))
        {
            return;
        }
        object Cost = Store.SelectResult(@"
select LastCost from ProductSupplier
where IsActive = 1 and ProductId = :ProductId and LastCost is not null
  and (SupplierId = :SupplierId or IsDefault = 1)
order by case when SupplierId = :SupplierId then 0 else 1 end, IsDefault desc, Id",
            null, new SqlParams().Add("ProductId", Line["ProductId"]).Add("SupplierId", CurrentRow["PersonId"]));
        if (!Sys.IsNull(Cost))
        {
            Line["UnitPrice"] = Convert.ToDecimal(Cost);
        }
    }

    /// <summary>
    /// Gets the trade family for purchasing documents.
    /// </summary>
    protected sealed override int TradeType => (int)MiniErp.Common.TradeType.Purchases;

    /// <summary>
    /// Gets the role required for a purchase supplier.
    /// </summary>
    protected sealed override string PartnerRole => "SUP";

    /// <summary>
    /// Gets the user-facing supplier name.
    /// </summary>
    protected sealed override string PartnerTitle => "supplier";
}
