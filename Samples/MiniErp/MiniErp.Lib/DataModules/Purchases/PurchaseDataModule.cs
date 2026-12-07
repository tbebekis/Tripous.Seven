namespace MiniErp.Lib;

/// <summary>
/// Maintains supplier defaults and resolves purchasing prices from product supplier costs.
/// </summary>
public abstract class PurchaseDataModule : TradeDataModule
{
    // ● private
    /// <summary>
    /// Suggests a purchase price in the line's unit.
    /// </summary>
    void SetPurchasePrice(DataRow Line)
    {
        decimal? Price = ResolveCommercialPrice(Line, Line["UnitOfMeasureId"]);
        if (Price.HasValue)
        {
            Line["UnitPrice"] = Price.Value;
        }
    }

    // ● protected
    /// <summary>
    /// Reprices a proposal for a new unit or quantity while retaining manual prices.
    /// </summary>
    protected override void ColumnChanging(MemTable Table, DataColumnChangeEventArgs Args)
    {
        base.ColumnChanging(Table, Args);
        DataRow Line = Args.Row;
        string Field = Args.Column.ColumnName;
        if (IsCommitting || State is not (DataMode.Insert or DataMode.Edit)
            || Table.TableName != "TradeLine" || Field is not ("UnitOfMeasureId" or "Quantity")
            || Line.RowState is DataRowState.Detached or DataRowState.Deleted
            || Line.IsNull("UnitOfMeasureId") || Equals(Line[Field], Args.ProposedValue))
        {
            return;
        }

        decimal? NewPrice = Field == "UnitOfMeasureId"
            ? ResolveCommercialPrice(Line, Args.ProposedValue)
            : ResolveCommercialPrice(Line, Line["UnitOfMeasureId"], Sys.IsNull(Args.ProposedValue) ? 0m : Convert.ToDecimal(Args.ProposedValue));
        if (!NewPrice.HasValue)
        {
            return;
        }

        decimal Price = Line.Field<decimal?>("UnitPrice") ?? 0m;
        if (Price == 0m || Price == ResolveCommercialPrice(Line, Line["UnitOfMeasureId"]))
        {
            Line["UnitPrice"] = NewPrice.Value;
        }
    }
    /// <summary>
    /// Refreshes purchase prices when the document pricing context changes.
    /// </summary>
    protected override void ColumnChanged(MemTable Table, DataColumnChangeEventArgs Args)
    {
        base.ColumnChanged(Table, Args);
        if (IsCommitting || State is not (DataMode.Insert or DataMode.Edit)
            || Args.Row.RowState is DataRowState.Detached or DataRowState.Deleted)
        {
            return;
        }
        string Field = Args.Column.ColumnName;
        if (Table == ItemTable && Field is "PersonId" or "TradeDate" or "TradeTypeId" or "PriceListTypeId" or "CurrencyId")
        {
            foreach (DataRow Line in GetTable("TradeLine").Rows.Cast<DataRow>().Where(Row => Row.RowState != DataRowState.Deleted))
            {
                SetPurchasePrice(Line);
            }
        }
        if (Table.TableName == "TradeLine" && Field == "ProductId")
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
