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
        if (CurrentRow == null || !Line.IsNull("SourceTradeLineId") || Line.IsNull("ProductId") ||
            CurrentRow.IsNull("PriceListTypeId") || CurrentRow.IsNull("CurrencyId"))
        {
            return;
        }

        DateTime Date = CurrentRow.Field<DateTime?>("TradeDate") ?? DateTime.Today;
        DataRow Price = Store.SelectResults(@"
select P.UnitPrice, T.IsTaxIncluded
from PriceList P
join PriceListType T on T.Id = P.PriceListTypeId
join Product Product on Product.Id = P.ProductId
where P.IsActive = 1 and T.IsActive = 1
  and P.PriceListTypeId = :TypeId and P.ProductId = :ProductId and T.CurrencyId = :CurrencyId
  and P.UnitOfMeasureId = coalesce(:UnitId, Product.PrimaryUnitOfMeasureId)
  and P.MinQuantity <= :Quantity
  and (P.CustomerId = :CustomerId or P.CustomerId is null)
  and (P.ValidFrom is null or P.ValidFrom <= :Date)
  and (P.ValidTo is null or P.ValidTo >= :Date)
order by case when P.CustomerId = :CustomerId then 0 else 1 end,
         P.MinQuantity desc, case when P.ValidFrom is null then 1 else 0 end, P.ValidFrom desc, P.Id",
            new SqlParams().Add("TypeId", CurrentRow["PriceListTypeId"]).Add("ProductId", Line["ProductId"])
                .Add("CurrencyId", CurrentRow["CurrencyId"]).Add("UnitId", Line["UnitOfMeasureId"])
                .Add("Quantity", Math.Abs(Line.Field<decimal?>("Quantity") ?? 0m))
                .Add("CustomerId", CurrentRow["PersonId"]).Add("Date", Date.Date));
        if (Price != null)
        {
            decimal UnitPrice = Convert.ToDecimal(Price["UnitPrice"]);
            if (Convert.ToBoolean(Price["IsTaxIncluded"]))
            {
                UnitPrice = GetTaxExclusiveUnitPrice(Line, UnitPrice);
            }
            if (!Equals(Line["UnitPrice"], UnitPrice))
            {
                Line["UnitPrice"] = UnitPrice;
            }
        }
    }
}
