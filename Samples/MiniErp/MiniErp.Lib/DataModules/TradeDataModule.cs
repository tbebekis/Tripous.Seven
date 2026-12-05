namespace MiniErp.Lib;

/// <summary>
/// Maintains commercial draft lines, product snapshots and pre-tax amounts.
/// </summary>
public abstract class TradeDataModule : DocumentDataModule
{
    // ● private fields
    bool fCalculatingAmounts;

    // ● private
    /// <summary>
    /// Stores the selected product's code and name on the draft line.
    /// </summary>
    void SetProductSnapshot(DataRow Line)
    {
        DataRow Product = Store.SelectResults("select Code, Name from Product where Id = :Id and IsActive = 1",
            new SqlParams().Add("Id", Line["ProductId"]));
        if (Product == null)
        {
            throw new InvalidOperationException("Select an active product for each new or changed order line.");
        }

        Line["ProductCode"] = Product["Code"];
        Line["ProductName"] = Product["Name"];
    }
    /// <summary>
    /// Rounds commercial amounts to the document precision.
    /// </summary>
    static decimal RoundAmount(decimal Value)
    {
        return Math.Round(Value, 4, MidpointRounding.AwayFromZero);
    }
    /// <summary>
    /// Updates a calculated value only when it has changed.
    /// </summary>
    static void SetAmount(DataRow Row, string Field, decimal Value)
    {
        if (!Equals(Row[Field], Value))
        {
            Row[Field] = Value;
        }
    }
    /// <summary>
    /// Keeps discount percent and amount in sync, using the edited field as the input.
    /// </summary>
    static decimal CalculateDiscount(DataRow Row, decimal BaseAmount, bool UseAmount)
    {
        decimal Percent = Row.Field<decimal?>("DiscountPercent") ?? 0;
        decimal Discount = Row.Field<decimal?>("DiscountAmount") ?? 0;
        decimal EligibleAmount = Math.Max(0, BaseAmount);

        if (UseAmount)
        {
            Discount = Math.Clamp(Discount, 0, EligibleAmount);
            Percent = EligibleAmount == 0 ? 0 : RoundAmount(Discount * 100 / EligibleAmount);
        }
        else
        {
            Percent = Math.Clamp(Percent, 0, 100);
            Discount = RoundAmount(EligibleAmount * Percent / 100);
        }

        SetAmount(Row, "DiscountPercent", Percent);
        SetAmount(Row, "DiscountAmount", Discount);
        return Discount;
    }
    /// <summary>
    /// Recalculates line discounts, the document discount, and totals before tax.
    /// </summary>
    void RecalculateAmounts(DataRow ChangedRow = null, string ChangedField = null)
    {
        if (fCalculatingAmounts || CurrentRow == null)
        {
            return;
        }

        fCalculatingAmounts = true;
        try
        {
            DataRow[] Lines = GetTable("TradeLine").Rows.Cast<DataRow>()
                .Where(Line => Line.RowState != DataRowState.Deleted).ToArray();
            foreach (DataRow Line in Lines)
            {
                decimal Quantity = Line.Field<decimal?>("Quantity") ?? 0;
                decimal Price = Line.Field<decimal?>("UnitPrice") ?? 0;
                decimal Gross = RoundAmount(Quantity * Price);
                bool UseAmount = ReferenceEquals(Line, ChangedRow)
                    ? ChangedField == "DiscountAmount"
                    : Equals(Line["GrossAmount"], Gross) && !Line.IsNull("DiscountAmount");
                decimal Net = Gross - CalculateDiscount(Line, Gross, UseAmount);

                SetAmount(Line, "GrossAmount", Gross);
                SetAmount(Line, "NetAmount", Net);
                SetAmount(Line, "NetUnitPrice", Quantity == 0 ? 0 : RoundAmount(Net / Quantity));
            }

            decimal Subtotal = RoundAmount(Lines.Sum(Line => Line.Field<decimal>("NetAmount")));
            bool UseHeaderAmount = ReferenceEquals(CurrentRow, ChangedRow)
                ? ChangedField == "DiscountAmount"
                : Equals(CurrentRow["LinesAmount"], Subtotal) && !CurrentRow.IsNull("DiscountAmount");
            decimal Discount = CalculateDiscount(CurrentRow, Subtotal, UseHeaderAmount);
            AllocateDocumentDiscount(Lines, Discount);
            SetAmount(CurrentRow, "LinesAmount", Subtotal);
            SetAmount(CurrentRow, "NetAmount", Subtotal - Discount);
            SetAmount(CurrentRow, "TotalAmount", Subtotal - Discount);
        }
        finally
        {
            fCalculatingAmounts = false;
        }
    }
    /// <summary>
    /// Distributes the document discount over eligible lines and assigns any rounding remainder.
    /// </summary>
    static void AllocateDocumentDiscount(DataRow[] Lines, decimal Discount)
    {
        decimal BaseAmount = Lines.Sum(Line => Math.Max(0, Line.Field<decimal>("NetAmount")));
        decimal EligibleAmount = BaseAmount;
        decimal Remaining = Discount;
        foreach (DataRow Line in Lines)
        {
            decimal Net = Line.Field<decimal>("NetAmount");
            decimal Share = 0;
            if (Net > 0 && Remaining > 0)
            {
                Share = Net == EligibleAmount ? Remaining : Math.Min(Remaining, RoundAmount(Discount * Net / BaseAmount));
                EligibleAmount -= Net;
                Remaining -= Share;
            }

            SetAmount(Line, "DocumentDiscountAmount", Share);
            SetAmount(Line, "TotalAmount", Net - Share);
        }
    }
    /// <summary>
    /// Refreshes the calculated amounts after a line is removed.
    /// </summary>
    void TradeLine_RowDeleted(object Sender, DataRowChangeEventArgs Args)
    {
        if (State is DataMode.Insert or DataMode.Edit)
        {
            RecalculateAmounts();
        }
    }

    // ● protected
    /// <summary>
    /// Recalculates the draft amounts after an edit to a commercial input.
    /// </summary>
    protected override void ColumnChanged(MemTable Table, DataColumnChangeEventArgs Args)
    {
        base.ColumnChanged(Table, Args);
        if (fCalculatingAmounts || State is not (DataMode.Insert or DataMode.Edit) ||
            Args.Row.RowState is DataRowState.Detached or DataRowState.Deleted)
        {
            return;
        }

        string Field = Args.Column.ColumnName;
        bool LineChanged = Table.TableName == "TradeLine" && Field is "Quantity" or "UnitPrice" or "DiscountPercent" or "DiscountAmount";
        bool HeaderChanged = Table == ItemTable && Field is "DiscountPercent" or "DiscountAmount";
        if (LineChanged || HeaderChanged)
        {
            RecalculateAmounts(Args.Row, Field);
        }
    }
    /// <summary>
    /// Includes a newly added line in the calculated totals.
    /// </summary>
    protected override void NewRowAdded(MemTable Table, DataTableNewRowEventArgs Args)
    {
        base.NewRowAdded(Table, Args);
        if (State is DataMode.Insert or DataMode.Edit && Table.TableName == "TradeLine" && CurrentRow != null)
        {
            RecalculateAmounts();
        }
    }
    /// <summary>
    /// Initializes commercial drafts with the trade type and current date.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        CurrentRow["TradeTypeId"] = TradeType;
        CurrentRow["TradeDate"] = DateTime.Today;
    }
    /// <summary>
    /// Validates, numbers and recalculates the draft lines before saving.
    /// </summary>
    protected override void Committing(bool Reselect)
    {
        base.Committing(Reselect);
        int DisplayOrder = 0;
        foreach (DataRow Line in GetTable("TradeLine").Rows)
        {
            if (Line.RowState == DataRowState.Deleted)
            {
                continue;
            }

            decimal Quantity = Convert.ToDecimal(Line["Quantity"]);
            decimal Price = Convert.ToDecimal(Line["UnitPrice"]);
            if (Quantity <= 0 || Price < 0)
            {
                throw new InvalidOperationException("Order lines need a positive quantity and a nonnegative unit price.");
            }

            if (Line.RowState == DataRowState.Added ||
                !Equals(Line["ProductId", DataRowVersion.Original], Line["ProductId"]))
            {
                SetProductSnapshot(Line);
            }

            Line["DisplayOrder"] = ++DisplayOrder;
        }

        RecalculateAmounts();
    }

    // ● public
    /// <summary>
    /// Connects the line-deletion notification after the order tables are initialized.
    /// </summary>
    public override void Initialize(ModuleDef Definition)
    {
        base.Initialize(Definition);
        GetTable("TradeLine").RowDeleted += TradeLine_RowDeleted;
    }
    /// <summary>
    /// Verifies the document's commercial family before saving.
    /// </summary>
    public override void CheckCanCommit(bool Reselect)
    {
        base.CheckCanCommit(Reselect);
        if (Convert.ToInt32(CurrentRow["TradeTypeId"]) != TradeType)
        {
            throw new InvalidOperationException("The document has the wrong trade type.");
        }
    }

    // ● properties
    /// <summary>
    /// Gets the status field on the commercial document header.
    /// </summary>
    protected sealed override string StatusFieldName => "TradeStatusId";
    /// <summary>
    /// Gets the trade type for this commercial document family.
    /// </summary>
    protected abstract int TradeType { get; }
}
