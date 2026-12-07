namespace MiniErp.Lib;

public abstract partial class SalesDataModule
{
    bool fAddingPriceLine;

    /// <summary>
    /// Refreshes sales prices when the inputs to the price list change.
    /// </summary>
    protected override void ColumnChanged(MemTable Table, DataColumnChangeEventArgs Args)
    {
        base.ColumnChanged(Table, Args);
        if (fAddingPriceLine || IsCommitting || State is not (DataMode.Insert or DataMode.Edit) ||
            Args.Row.RowState is DataRowState.Detached or DataRowState.Deleted)
        {
            return;
        }

        string Field = Args.Column.ColumnName;
        if (Table == ItemTable && Field is "PersonId" or "TradeDate" or "TradeTypeId" or "PriceListTypeId" or "CurrencyId")
        {
            foreach (DataRow Line in GetTable("TradeLine").Rows)
            {
                if (Line.RowState != DataRowState.Deleted)
                {
                    ApplySalesPrice(Line);
                }
            }
        }
        else if (Table.TableName == "TradeLine" && Field is "ProductId" or "UnitOfMeasureId" or "Quantity" or "TaxProductGroupId")
        {
            ApplySalesPrice(Args.Row);
        }
    }

    /// <summary>
    /// Assigns a price to a populated new line that has no price yet.
    /// </summary>
    protected override void NewRowAdded(MemTable Table, DataTableNewRowEventArgs Args)
    {
        if (Table.TableName != "TradeLine" || State is not (DataMode.Insert or DataMode.Edit))
        {
            base.NewRowAdded(Table, Args);
            return;
        }

        fAddingPriceLine = true;
        try
        {
            base.NewRowAdded(Table, Args);
        }
        finally
        {
            fAddingPriceLine = false;
        }
        if ((Args.Row.Field<decimal?>("UnitPrice") ?? 0m) == 0m)
        {
            ApplySalesPrice(Args.Row);
        }
    }

    /// <summary>
    /// Applies customer and quantity precedence while retaining the price of transformed lines.
    /// </summary>
    void ApplySalesPrice(DataRow Line)
    {
        decimal? Price = ResolveCommercialPrice(Line, Line["UnitOfMeasureId"]);
        if (Price.HasValue && !Equals(Line["UnitPrice"], Price.Value))
        {
            Line["UnitPrice"] = Price.Value;
        }
    }
}
