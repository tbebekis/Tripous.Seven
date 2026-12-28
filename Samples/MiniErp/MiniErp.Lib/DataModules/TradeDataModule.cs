namespace MiniErp.Lib;

/// <summary>
/// Maintains commercial draft lines, product snapshots and document amounts.
/// </summary>
public abstract partial class TradeDataModule : DocumentDataModule
{
    // ● private fields
    bool fCalculatingAmounts;

    // ● private
    /// <summary>
    /// Stores the selected product's code and name on the draft line.
    /// </summary>
    void SetProductSnapshot(DataRow Line, bool ReplaceName = false)
    {
        DataRow Product = Store.SelectResults(@"
select Code, Name, TaxProductGroupId
from Product
where Id = :Id
    and (IsActive is not null and IsActive <> 0)",
            new SqlParams().Add("Id", Line["ProductId"]));
        if (Product == null)
        {
            throw new InvalidOperationException("Select an active product for each new or changed order line.");
        }

        Line["ProductCode"] = Product["Code"];
        if (ReplaceName || Line.IsNull("ProductName"))
        {
            Line["ProductName"] = Product["Name"];
        }
        Line["TaxProductGroupId"] = Product["TaxProductGroupId"];
    }
    /// <summary>
    /// Rounds commercial amounts to the document precision.
    /// </summary>
    protected static decimal RoundAmount(decimal Value)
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
    /// Recalculates line discounts, the document discount, and taxes.
    /// </summary>
    internal void RecalculateAmounts(DataRow ChangedRow = null, string ChangedField = null, bool SaveTaxes = false)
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
                bool UseAmount = ReferenceEquals(Line, ChangedRow) && ChangedField is "DiscountAmount" or "DiscountPercent"
                    ? ChangedField == "DiscountAmount"
                    : Equals(Line["GrossAmount"], Gross) && !Line.IsNull("DiscountAmount");
                decimal Net = Gross - CalculateDiscount(Line, Gross, UseAmount);

                SetAmount(Line, "GrossAmount", Gross);
                SetAmount(Line, "NetAmount", Net);
                SetAmount(Line, "NetUnitPrice", Quantity == 0 ? 0 : RoundAmount(Net / Quantity));
            }

            decimal Subtotal = RoundAmount(Lines.Sum(Line => Line.Field<decimal>("NetAmount")));
            bool UseHeaderAmount = ReferenceEquals(CurrentRow, ChangedRow) && ChangedField is "DiscountAmount" or "DiscountPercent"
                ? ChangedField == "DiscountAmount"
                : Equals(CurrentRow["LinesAmount"], Subtotal) && !CurrentRow.IsNull("DiscountAmount");
            decimal Discount = CalculateDiscount(CurrentRow, Subtotal, UseHeaderAmount);
            AllocateDocumentDiscount(Lines, Discount);
            SetAmount(CurrentRow, "LinesAmount", Subtotal);
            decimal Charges = CurrentRow.Field<decimal?>("ChargesAmount") ?? 0m;
            decimal NetAmount = RoundAmount(Subtotal - Discount + Charges);
            SetAmount(CurrentRow, "NetAmount", NetAmount);
            decimal Tax = CalculateTaxes(Lines, SaveTaxes);
            SetAmount(CurrentRow, "TaxAmount", Tax);
            SetAmount(CurrentRow, "TotalAmount", RoundAmount(NetAmount + Tax));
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

    /// <summary>
    /// Requires a trading partner and currency before entering commercial lines.
    /// </summary>
    public override bool CanAddDetailLine(MemTable Detail)
    {
        return base.CanAddDetailLine(Detail) && (Detail.TableName != "TradeLine" ||
            (!Detail.Master.CurrentRow.IsNull("PersonId") && !Detail.Master.CurrentRow.IsNull("CurrencyId")));
    }

    // ● protected
    /// <summary>
    /// Recalculates the commercial totals for a restored draft.
    /// </summary>
    protected override void RecalculateDraft(DataRow ChangedRow, string FieldName)
    {
        RecalculateAmounts(ChangedRow, FieldName);
    }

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
        bool AddressChanged = Table == ItemTable && (Field.StartsWith("Billing", StringComparison.Ordinal)
            || Field.StartsWith("Shipping", StringComparison.Ordinal));
        if (Table == ItemTable && Field == "PersonId")
        {
            SetPartner(Args.Row);
            Args.Row["DestinationTaxJurisdictionId"] = DBNull.Value;
        }
        else if (Table == ItemTable && Field == "BranchId")
        {
            Args.Row["OriginTaxJurisdictionId"] = DBNull.Value;
        }
        else if (AddressChanged)
        {
            Args.Row["DestinationTaxJurisdictionId"] = DBNull.Value;
        }
        if (Table.TableName == "TradeLine" && Field == "UnitOfMeasureId" && !Args.Row.IsNull("UnitOfMeasureId"))
        {
            RefreshCommercialUnit(Args.Row);
        }
        bool LineChanged = Table.TableName == "TradeLine" && Field is "ProductId" or "Quantity" or "UnitPrice"
            or "DiscountPercent" or "DiscountAmount" or "TaxProductGroupId";
        bool HeaderChanged = AddressChanged || Table == ItemTable && Field is "DiscountPercent" or "DiscountAmount"
            or "ChargesAmount" or "TradeDate" or "BranchId" or "PersonId" or "TaxBusinessGroupId"
            or "OriginTaxJurisdictionId" or "DestinationTaxJurisdictionId";
        if (LineChanged || HeaderChanged)
        {
            if (LineChanged && Field == "ProductId")
            {
                if (Args.Row.HasVersion(DataRowVersion.Proposed) &&
                    Equals(Args.Row["ProductId", DataRowVersion.Current], Args.ProposedValue))
                {
                    return;
                }
                RefreshCommercialUnit(Args.Row, ProductChanged: true);
                if (Args.Row.IsNull("ProductId"))
                {
                    Args.Row["ProductCode"] = DBNull.Value;
                    Args.Row["ProductName"] = DBNull.Value;
                    Args.Row["TaxProductGroupId"] = DBNull.Value;
                }
                else
                {
                    SetProductSnapshot(Args.Row, ReplaceName: true);
                }
            }
            RecalculateAmounts(Args.Row, Field);
        }
    }
    /// <summary>
    /// Defaults the quantity before the caller populates a new commercial line.
    /// </summary>
    protected override void NewRowAdding(MemTable Table, DataTableNewRowEventArgs Args)
    {
        base.NewRowAdding(Table, Args);
        if (Table.TableName == "TradeLine" && State is DataMode.Insert or DataMode.Edit)
        {
            string Value = Config.GetValue($"{CommercialSettingsGroup}.DefaultQuantity", UserContext, Store);
            if (decimal.TryParse(Value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal Quantity) && Quantity > 0m)
            {
                Args.Row["Quantity"] = Quantity;
            }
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
            if (!Args.Row.IsNull("ProductId") && Args.Row.IsNull("SourceTradeLineId"))
            {
                RefreshCommercialUnit(Args.Row);
                Args.Row["TaxProductGroupId"] = Store.SelectResult("select TaxProductGroupId from Product where Id = :Id", DBNull.Value,
                    new SqlParams().Add("Id", Args.Row["ProductId"])) ?? DBNull.Value;
            }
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
        AppSettings.ApplyCommercialDefaults(CommercialSettingsGroup, CurrentRow, UserContext, Store);
    }
    /// <summary>
    /// Rejects zero-priced lines unless the active trade family permits them.
    /// </summary>
    void ValidateZeroUnitPrices()
    {
        int LineNumber = 0;
        foreach (DataRow Line in GetTable("TradeLine").Rows)
        {
            if (Line.RowState == DataRowState.Deleted)
            {
                continue;
            }

            LineNumber++;
            if (Line.Field<decimal?>("UnitPrice") != 0m)
            {
                continue;
            }

            string Setting = TradeType == (int)MiniErp.Common.TradeType.Purchases
                ? AppSettings.AllowZeroPurchaseUnitPrice
                : AppSettings.AllowZeroSalesUnitPrice;
            if (!bool.TryParse(Config.GetValue(Setting, UserContext, Store), out bool Allowed) || !Allowed)
            {
                throw new InvalidOperationException($"Line {LineNumber}: Unit price must be greater than zero.");
            }
            return;
        }
    }

    /// <summary>
    /// Validates, numbers and recalculates the draft lines before saving.
    /// </summary>
    protected override void Committing(bool Reselect)
    {
        CheckPartner();
        base.Committing(Reselect);
        PrepareCommercialLines(Saving: true);
        int DisplayOrder = 0;
        foreach (DataRow Line in GetTable("TradeLine").Rows)
        {
            if (Line.RowState == DataRowState.Deleted)
            {
                continue;
            }

            // A transformed line already carries its source snapshot and may have been edited.
            if (Line.IsNull("SourceTradeLineId") &&
                (Line.RowState == DataRowState.Added ||
                 !Equals(Line["ProductId", DataRowVersion.Original], Line["ProductId"])))
            {
                SetProductSnapshot(Line);
            }

            Line["DisplayOrder"] = ++DisplayOrder;
        }

        RecalculateAmounts(SaveTaxes: true);
    }

    /// <summary>
    /// Recovers a product change saved without a calculation request. Restored rows
    /// have the incoming values in both versions, so compare with the stored draft.
    /// </summary>
    void PrepareRestoredProductChanges()
    {
        DataRow[] Lines = GetTable("TradeLine").Rows.Cast<DataRow>()
            .Where(Line => Line.RowState == DataRowState.Modified && Line.IsNull("SourceTradeLineId")
                && Equals(Line["ProductId"], Line["ProductId", DataRowVersion.Original])).ToArray();
        if (Lines.Length == 0)
        {
            return;
        }

        using (DataTable tblStored = Store.Select(@"
select Id, ProductId, ProductCode, UnitOfMeasureId, UnitPrice
from TradeLine
where TradeId = :TradeId", new SqlParams().Add("TradeId", Id)))
        {
            Dictionary<string, DataRow> Stored = tblStored.Rows.Cast<DataRow>().ToDictionary(Row => Row.Field<string>("Id"));
            foreach (DataRow Line in Lines)
            {
                if (!Stored.TryGetValue(Line.Field<string>("Id"), out DataRow Previous)
                    || Equals(Line["ProductId"], Previous["ProductId"])
                    || !Equals(Line["ProductCode"], Previous["ProductCode"]))
                {
                    continue;
                }

                decimal Price = Line.Field<decimal>("UnitPrice");
                bool ManualPrice = Price != Convert.ToDecimal(Previous["UnitPrice"]);
                if (Line.IsNull("UnitOfMeasureId") || Equals(Line["UnitOfMeasureId"], Previous["UnitOfMeasureId"]))
                {
                    RefreshCommercialUnit(Line, ProductChanged: true);
                }
                SetProductSnapshot(Line, ReplaceName: true);
                Line["UnitPrice"] = ManualPrice ? Price : ResolveCommercialPrice(Line, Line["UnitOfMeasureId"]) ?? 0m;
            }
        }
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
    /// Verifies the document family, addresses and zero-price rules before saving.
    /// </summary>
    public override void CheckCanCommit(bool Reselect)
    {
        base.CheckCanCommit(Reselect);
        if (CurrentRow.IsNull("TradeDate"))
        {
            throw new TripousBusinessException("Enter a document date before saving.");
        }

        if (Convert.ToInt32(CurrentRow["TradeTypeId"]) != TradeType)
        {
            throw new InvalidOperationException("The document has the wrong trade type.");
        }
        ValidateDocumentAddresses();
        ValidateTaxBusinessGroup();
        ValidateCurrency();
        PrepareRestoredProductChanges();
        ValidateZeroUnitPrices();
    }

    /// <summary>
    /// Requires complete addresses and at least one commercial line before posting.
    /// </summary>
    protected override void CheckCanPost()
    {
        base.CheckCanPost();
        PrepareCommercialLines(Saving: false);
        ValidateDocumentAddresses();
        ValidateTaxBusinessGroup();
        ValidateCurrency();
        ValidateZeroUnitPrices();
        if (GetTable("TradeLine").Rows.Count == 0)
        {
            throw new InvalidOperationException("Add at least one line before posting.");
        }
    }

    /// <summary>
    /// Requires a valid currency for the commercial document.
    /// </summary>
    void ValidateCurrency()
    {
        object Currency = Store.SelectResult("select Id from Currency where Id = :Id", null,
            new SqlParams().Add("Id", CurrentRow["CurrencyId"]));
        if (Sys.IsNull(Currency))
        {
            throw new InvalidOperationException("Select a valid currency for the document.");
        }
    }

    /// <summary>
    /// Gets the settings group shared by the document's trade family.
    /// </summary>
    string CommercialSettingsGroup => TradeType == (int)MiniErp.Common.TradeType.Purchases ? "Purchases" : "Sales";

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
