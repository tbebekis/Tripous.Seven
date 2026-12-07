namespace MiniErp.Lib;

public abstract partial class TradeDataModule
{
    /// <summary>
    /// Creates the configured tax resolver for the current sales or purchase family.
    /// </summary>
    ITaxResolver CreateTaxResolver()
    {
        return AppSettings.CreateResolver<ITaxResolver>($"{CommercialSettingsGroup}.TaxResolverClassName", UserContext, Store);
    }

    /// <summary>
    /// Uses the document jurisdictions when set, with the branch and destination address as fallbacks.
    /// </summary>
    TaxResolveArgs CreateTaxContext()
    {
        DataRow Branch = Store.SelectResults(
            "select CountryId, PostalCode from CompanyBranch where Id = :Id",
            new SqlParams().Add("Id", CurrentRow["BranchId"]));
        string Prefix = CurrentRow.IsNull("ShippingCountryId") ? "Billing" : "Shipping";

        return new TaxResolveArgs
        {
            TradeId = CurrentRow.Field<string>("Id"),
            DocumentTypeId = CurrentRow.Field<string>("DocumentTypeId"),
            TradeType = (MiniErp.Common.TradeType)TradeType,
            TradeDate = CurrentRow.Field<DateTime?>("TradeDate") ?? DateTime.Today,
            PersonId = CurrentRow.Field<string>("PersonId"),
            TaxBusinessGroupId = CurrentRow.Field<string>("TaxBusinessGroupId"),
            OriginTaxJurisdictionId = CurrentRow.Field<string>("OriginTaxJurisdictionId"),
            DestinationTaxJurisdictionId = CurrentRow.Field<string>("DestinationTaxJurisdictionId"),
            OriginAddress = new PersonAddress
            {
                CountryId = Branch?.Field<string>("CountryId"),
                PostalCode = Branch?.Field<string>("PostalCode"),
            },
            DestinationAddress = new PersonAddress
            {
                CountryId = CurrentRow.Field<string>(Prefix + "CountryId"),
                Region = CurrentRow.Field<string>(Prefix + "Region"),
                PostalCode = CurrentRow.Field<string>(Prefix + "PostalCode"),
            },
        };
    }

    /// <summary>
    /// Removes included tax using the tax context of the selected product and document.
    /// </summary>
    protected decimal GetTaxExclusiveUnitPrice(DataRow Line, decimal UnitPrice)
    {
        if (UnitPrice == 0m)
        {
            return 0m;
        }

        TaxResolveArgs Context = CreateTaxContext();
        Context.TradeLineId = Line.Field<string>("Id");
        Context.ProductId = Line.Field<string>("ProductId");
        Context.TaxProductGroupId = Line.Field<string>("TaxProductGroupId");
        Context.TaxableAmount = UnitPrice;
        decimal TaxPercent = CreateTaxResolver().Resolve(Context).TaxPercent;
        return TaxPercent == 0m ? UnitPrice : RoundAmount(UnitPrice / (1m + TaxPercent / 100m));
    }

    /// <summary>
    /// Calculates tax on each discounted line and updates snapshots when saving.
    /// </summary>
    decimal CalculateTaxes(DataRow[] Lines, bool SaveTaxes)
    {
        TaxResolveArgs Context = CreateTaxContext();
        ITaxResolver Resolver = CreateTaxResolver();
        List<(DataRow Line, TaxResult Tax)> Results = new();
        decimal Tax = 0;
        foreach (DataRow Line in Lines)
        {
            Context.TradeLineId = Line.Field<string>("Id");
            Context.ProductId = Line.Field<string>("ProductId");
            Context.TaxProductGroupId = Line.Field<string>("TaxProductGroupId");
            Context.TaxableAmount = RoundAmount(Line.Field<decimal>("NetAmount") - Line.Field<decimal>("DocumentDiscountAmount"));
            TaxResult Result = Resolver.Resolve(Context);
            if (SaveTaxes)
            {
                ValidateTax(Line, Context, Result);
                Results.Add((Line, Result));
            }
            SetAmount(Line, "TaxPercent", Result.TaxPercent);
            SetAmount(Line, "TaxAmount", Result.TaxAmount);
            SetAmount(Line, "TotalAmount", RoundAmount(Context.TaxableAmount + Result.TaxAmount));
            Line["IsTaxExempt"] = Result.IsExempt;
            Line["IsReverseCharge"] = Result.IsReverseCharge;
            Tax += Result.TaxAmount;

        }

        if (SaveTaxes)
        {
            SaveTaxBreakdown(Results);
        }
        return RoundAmount(Tax);
    }

    /// <summary>
    /// Rebuilds the validated line components and the document summary before writing.
    /// </summary>
    void SaveTaxBreakdown(List<(DataRow Line, TaxResult Tax)> Results)
    {
        MemTable tblLineTax = GetTable("TradeLineTax");
        DeleteTaxRows(tblLineTax);
        foreach (var (Line, Tax) in Results)
        {
            foreach (TaxComponent Component in Tax.Components)
            {
                AddTaxComponent(tblLineTax, Line, Component);
            }
        }

        TaxResult Jurisdictions = Results.Select(Item => Item.Tax).FirstOrDefault(Item =>
            !string.IsNullOrWhiteSpace(Item.OriginTaxJurisdictionId) && !string.IsNullOrWhiteSpace(Item.DestinationTaxJurisdictionId));
        if (Jurisdictions != null)
        {
            CurrentRow["OriginTaxJurisdictionId"] = Jurisdictions.OriginTaxJurisdictionId;
            CurrentRow["DestinationTaxJurisdictionId"] = Jurisdictions.DestinationTaxJurisdictionId;
        }
        SaveTaxSummary(Results.SelectMany(Item => Item.Tax.Components));
    }

    /// <summary>
    /// Requires a tax business group on the header even when there is no taxable amount.
    /// </summary>
    void ValidateTaxBusinessGroup()
    {
        if (string.IsNullOrWhiteSpace(CurrentRow.Field<string>("TaxBusinessGroupId")))
        {
            throw new InvalidOperationException("Tax business group is required.");
        }
    }

    /// <summary>
    /// Requires a resolved tax rule for each nonzero taxable line.
    /// </summary>
    static void ValidateTax(DataRow Line, TaxResolveArgs Context, TaxResult Result)
    {
        string Label = $"Line {Line["DisplayOrder"]}";
        if (string.IsNullOrWhiteSpace(Context.TaxProductGroupId))
        {
            throw new InvalidOperationException($"{Label}: Tax product group is required.");
        }
        if (Context.TaxableAmount == 0)
        {
            return;
        }
        if (string.IsNullOrWhiteSpace(Result.OriginTaxJurisdictionId) || string.IsNullOrWhiteSpace(Result.DestinationTaxJurisdictionId))
        {
            throw new InvalidOperationException($"{Label}: Origin and destination tax jurisdictions are required.");
        }
        if (Result.Components.Count == 0)
        {
            throw new InvalidOperationException($"{Label}: No applicable tax rule was found.");
        }
    }

    /// <summary>
    /// Removes active snapshots before rebuilding the tax breakdown.
    /// </summary>
    static void DeleteTaxRows(MemTable Table)
    {
        foreach (DataRow Row in Table.Rows.Cast<DataRow>().Where(Row => Row.RowState != DataRowState.Deleted).ToArray())
        {
            Row.Delete();
        }
    }

    /// <summary>
    /// Stores the tax component and its calculation inputs on the owning line.
    /// </summary>
    static void AddTaxComponent(MemTable Table, DataRow Line, TaxComponent Component)
    {
        DataRow Row = Table.NewRow();
        Row["TradeLineId"] = Line["Id"];
        Row["TaxRuleId"] = Component.TaxRuleId;
        Row["TaxRateId"] = Component.TaxRateId;
        Row["TaxJurisdictionId"] = Component.TaxJurisdictionId;
        Row["TaxClauseId"] = (object)Component.TaxClauseId ?? DBNull.Value;
        Row["SequenceNo"] = Component.SequenceNo;
        Row["TaxCalculationTypeId"] = (int)Component.TaxCalculationType;
        Row["TaxRatePercent"] = Component.TaxRatePercent;
        Row["TaxableAmount"] = Component.TaxableAmount;
        Row["TaxAmount"] = Component.TaxAmount;
        Row["IsExempt"] = Component.IsExempt;
        Row["IsReverseCharge"] = Component.IsReverseCharge;
        Row["TaxClauseText"] = Component.TaxClauseText;
        Table.Rows.Add(Row);
    }

    /// <summary>
    /// Stores document tax totals grouped by tax rule.
    /// </summary>
    void SaveTaxSummary(IEnumerable<TaxComponent> Components)
    {
        MemTable tblTax = GetTable("TradeTax");
        DeleteTaxRows(tblTax);
        foreach (IGrouping<string, TaxComponent> Group in Components.GroupBy(Item => Item.TaxRuleId, StringComparer.OrdinalIgnoreCase))
        {
            TaxComponent Component = Group.First();
            decimal TaxableAmount = RoundAmount(Group.Sum(Item => Item.TaxableAmount));
            decimal TaxAmount = RoundAmount(Group.Sum(Item => Item.TaxAmount));
            DataRow Row = tblTax.NewRow();
            Row["TradeId"] = CurrentRow["Id"];
            Row["TaxRuleId"] = Group.Key;
            Row["TaxRateId"] = Component.TaxRateId;
            Row["TaxRatePercent"] = Component.TaxRatePercent;
            Row["TaxableAmount"] = TaxableAmount;
            Row["TaxAmount"] = TaxAmount;
            Row["TotalAmount"] = RoundAmount(TaxableAmount + TaxAmount);
            tblTax.Rows.Add(Row);
        }
    }
}
