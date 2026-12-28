namespace MiniErp.Lib;

/// <summary>
/// Resolves indirect taxes by evaluating active <c>TaxRule</c> records.
/// </summary>
/// <remarks>
/// The resolver is country-neutral. Country, tax-zone, state, county, city,
/// and special-district behavior is defined by tax setup data rather than
/// hard-coded country rules.
/// </remarks>
public class TaxResolver : ITaxResolver
{
    // ● private fields
    readonly SqlStore fStore;
    readonly DbTransaction fTransaction;

    // ● private methods
    /// <summary>
    /// Rounds the amount to the document precision.
    /// </summary>
    static decimal RoundAmount(decimal Value)
    {
        return Math.Round(Value, 4, MidpointRounding.AwayFromZero);
    }
    /// <summary>
    /// Matches the address against the jurisdiction criteria.
    /// </summary>
    bool IsAddressMatch(DataRow Row, PersonAddress Address)
    {
        string CountryId = Row.Field<string>("CountryId");
        string RegionCode = Row.Field<string>("RegionCode");
        string PostalCodePattern = Row.Field<string>("PostalCodePattern");

        if (!string.IsNullOrWhiteSpace(CountryId) && !CountryId.IsSameText(Address.CountryId))
            return false;
        if (!string.IsNullOrWhiteSpace(RegionCode) && !RegionCode.IsSameText(Address.Region))
            return false;
        if (!IsPostalCodeMatch(PostalCodePattern, Address.PostalCode))
            return false;

        return !string.IsNullOrWhiteSpace(CountryId);
    }
    /// <summary>
    /// Matches a literal postal code or a prefix wildcard.
    /// </summary>
    bool IsPostalCodeMatch(string Pattern, string PostalCode)
    {
        if (string.IsNullOrWhiteSpace(Pattern))
            return true;
        if (string.IsNullOrWhiteSpace(PostalCode))
            return false;
        if (Pattern.EndsWith("*", StringComparison.Ordinal))
            return PostalCode.StartsWith(Pattern[..^1], StringComparison.OrdinalIgnoreCase);

        return Pattern.IsSameText(PostalCode);
    }
    /// <summary>
    /// Ranks jurisdiction criteria by specificity.
    /// </summary>
    int GetJurisdictionSpecificity(DataRow Row)
    {
        int Result = 0;

        if (!string.IsNullOrWhiteSpace(Row.Field<string>("CountryId")))
            Result += 1;
        if (!string.IsNullOrWhiteSpace(Row.Field<string>("RegionCode")))
            Result += 10;
        if (!string.IsNullOrWhiteSpace(Row.Field<string>("PostalCodePattern")))
            Result += 100;

        return Result;
    }
    /// <summary>
    /// Finds an active jurisdiction by identifier.
    /// </summary>
    DataRow FindJurisdiction(DataTable Table, string JurisdictionId)
    {
        if (string.IsNullOrWhiteSpace(JurisdictionId))
            return null;

        return Table.Rows.Cast<DataRow>().FirstOrDefault(Row => Row.Field<string>("Id").IsSameText(JurisdictionId));
    }
    /// <summary>
    /// Selects an explicit jurisdiction or resolves it from the address.
    /// </summary>
    DataRow ResolveJurisdiction(DataTable Table, string JurisdictionId, PersonAddress Address)
    {
        DataRow ExplicitRow = FindJurisdiction(Table, JurisdictionId);
        if (ExplicitRow != null)
            return ExplicitRow;
        if (Address == null || string.IsNullOrWhiteSpace(Address.CountryId))
            return null;

        return Table.Rows.Cast<DataRow>()
            .Where(Row => IsAddressMatch(Row, Address))
            .OrderByDescending(GetJurisdictionSpecificity)
            .ThenByDescending(Row => Convert.ToInt32(Row["JurisdictionTypeId"]))
            .FirstOrDefault();
    }
    /// <summary>
    /// Builds the path from the jurisdiction to its ancestors.
    /// </summary>
    List<string> GetJurisdictionPath(DataTable Table, DataRow Row)
    {
        List<string> Result = [];
        HashSet<string> Visited = new(StringComparer.OrdinalIgnoreCase);

        while (Row != null)
        {
            string Id = Row.Field<string>("Id");
            if (string.IsNullOrWhiteSpace(Id) || !Visited.Add(Id))
                break;

            Result.Add(Id);
            Row = FindJurisdiction(Table, Row.Field<string>("ParentId"));
        }

        return Result;
    }
    /// <summary>
    /// Identifies rules with a destination tax zone.
    /// </summary>
    bool IsTaxZoneRule(DataRow RuleRow, DataTable tblJurisdictions)
    {
        DataRow JurisdictionRow = FindJurisdiction(tblJurisdictions, RuleRow.Field<string>("DestinationTaxJurisdictionId"));
        return JurisdictionRow != null && Convert.ToInt32(JurisdictionRow["JurisdictionTypeId"]) == (int)TaxJurisdictionType.TaxZone;
    }
    /// <summary>
    /// Checks jurisdiction and tax zone requirements for a rule.
    /// </summary>
    bool IsRuleMatch(DataRow RuleRow, DataTable tblJurisdictions, DataRow OriginRow, DataRow DestinationRow, List<string> OriginPath, List<string> DestinationPath)
    {
        string RuleOriginId = RuleRow.Field<string>("OriginTaxJurisdictionId");
        string RuleDestinationId = RuleRow.Field<string>("DestinationTaxJurisdictionId");

        if (string.IsNullOrWhiteSpace(RuleOriginId)
            && string.IsNullOrWhiteSpace(RuleDestinationId)
            && OriginRow == null
            && DestinationRow == null)
            return false;
        if (!string.IsNullOrWhiteSpace(RuleOriginId) && !OriginPath.Contains(RuleOriginId, StringComparer.OrdinalIgnoreCase))
            return false;
        if (!string.IsNullOrWhiteSpace(RuleDestinationId) && !DestinationPath.Contains(RuleDestinationId, StringComparer.OrdinalIgnoreCase))
            return false;

        if (IsTaxZoneRule(RuleRow, tblJurisdictions))
        {
            if (OriginRow == null || DestinationRow == null)
                return false;
            if (OriginRow.Field<string>("Id").IsSameText(DestinationRow.Field<string>("Id")))
                return false;
            if (!OriginPath.Contains(RuleDestinationId, StringComparer.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }
    /// <summary>
    /// Prefers matching rules with explicit jurisdictions.
    /// </summary>
    List<DataRow> SelectRules(IEnumerable<DataRow> Rows)
    {
        List<DataRow> Result = Rows.ToList();

        if (Result.Any(Row => !string.IsNullOrWhiteSpace(Row.Field<string>("DestinationTaxJurisdictionId"))))
            Result = Result.Where(Row => !string.IsNullOrWhiteSpace(Row.Field<string>("DestinationTaxJurisdictionId"))).ToList();
        if (Result.Any(Row => !string.IsNullOrWhiteSpace(Row.Field<string>("OriginTaxJurisdictionId"))))
            Result = Result.Where(Row => !string.IsNullOrWhiteSpace(Row.Field<string>("OriginTaxJurisdictionId"))).ToList();

        return Result;
    }
    /// <summary>
    /// Loads active jurisdictions used by the resolver.
    /// </summary>
    DataTable LoadJurisdictions()
    {
        string SqlText = @"
select
    Id,
    ParentId,
    CountryId,
    JurisdictionTypeId,
    RegionCode,
    PostalCodePattern
from
    TaxJurisdiction
where
    (IsActive is not null and IsActive <> 0)
";

        return fTransaction == null ? fStore.Select(SqlText) : fStore.Select(fTransaction, SqlText);
    }
    /// <summary>
    /// Loads eligible rules for the tax groups and date.
    /// </summary>
    DataTable LoadRules(TaxResolveArgs Args, DateTime TradeDate)
    {
        string SqlText = @"
select
    R.Id,
    R.OriginTaxJurisdictionId,
    R.DestinationTaxJurisdictionId,
    R.TaxRateId,
    R.TaxClauseId,
    R.TaxCalculationTypeId,
    R.Priority,
    R.IsExempt,
    R.IsReverseCharge,
    Rate.TaxPercent as TaxRatePercent,
    coalesce(TaxClause.ClauseText, '') as ClauseText
from
    TaxRule R
    inner join TaxRate Rate on Rate.Id = R.TaxRateId
    left join TaxClause TaxClause on TaxClause.Id = R.TaxClauseId
where
    (R.IsActive is not null and R.IsActive <> 0)
    and (Rate.IsActive is not null and Rate.IsActive <> 0)
    and R.TaxBusinessGroupId = :TaxBusinessGroupId
    and R.TaxProductGroupId = :TaxProductGroupId
    and (R.TradeTypeId = 0 or R.TradeTypeId = :TradeTypeId)
    and (R.ValidFrom is null or R.ValidFrom <= :TradeDate)
    and (R.ValidTo is null or R.ValidTo >= :TradeDate)
order by
    R.Priority,
    R.Id
";

        SqlParams Params = new SqlParams()
            .Add("TaxBusinessGroupId", Args.TaxBusinessGroupId)
            .Add("TaxProductGroupId", Args.TaxProductGroupId)
            .Add("TradeTypeId", (int)Args.TradeType)
            .Add("TradeDate", TradeDate.Date);
        return fTransaction == null ? fStore.Select(SqlText, Params) : fStore.Select(fTransaction, SqlText, Params);
    }
    /// <summary>
    /// Calculates a single tax component in rule order.
    /// </summary>
    TaxComponent CalculateComponent(DataRow RuleRow, string OriginTaxJurisdictionId, string DestinationTaxJurisdictionId, decimal TaxableAmount, decimal PreviousTaxAmount, int SequenceNo)
    {
        TaxCalculationType CalculationType = (TaxCalculationType)Convert.ToInt32(RuleRow["TaxCalculationTypeId"]);
        decimal ComponentTaxableAmount = CalculationType == TaxCalculationType.TaxOnTax
            ? RoundAmount(TaxableAmount + PreviousTaxAmount)
            : TaxableAmount;
        decimal TaxRatePercent = Convert.ToDecimal(RuleRow["TaxRatePercent"]);
        bool IsExempt = Sys.ToBoolean(RuleRow["IsExempt"]);
        bool IsReverseCharge = Sys.ToBoolean(RuleRow["IsReverseCharge"]);
        decimal TaxAmount = IsExempt || IsReverseCharge
            ? 0
            : RoundAmount(ComponentTaxableAmount * TaxRatePercent / 100);
        string TaxJurisdictionId = RuleRow.Field<string>("DestinationTaxJurisdictionId");

        if (string.IsNullOrWhiteSpace(TaxJurisdictionId))
            TaxJurisdictionId = DestinationTaxJurisdictionId;
        if (string.IsNullOrWhiteSpace(TaxJurisdictionId))
            TaxJurisdictionId = RuleRow.Field<string>("OriginTaxJurisdictionId");
        if (string.IsNullOrWhiteSpace(TaxJurisdictionId))
            TaxJurisdictionId = OriginTaxJurisdictionId;

        return new TaxComponent
        {
            TaxRuleId = RuleRow.Field<string>("Id"),
            TaxRateId = RuleRow.Field<string>("TaxRateId"),
            TaxJurisdictionId = TaxJurisdictionId,
            TaxClauseId = RuleRow.Field<string>("TaxClauseId"),
            SequenceNo = SequenceNo,
            TaxCalculationType = CalculationType,
            TaxRatePercent = TaxRatePercent,
            TaxableAmount = ComponentTaxableAmount,
            TaxAmount = TaxAmount,
            IsExempt = IsExempt,
            IsReverseCharge = IsReverseCharge,
            TaxClauseText = RuleRow.Field<string>("ClauseText"),
        };
    }

    // ● construction
    /// <summary>
    /// Resolves rules using the document store.
    /// </summary>
    public TaxResolver(SqlStore Store)
        : this(Store, null)
    {
    }
    /// <summary>
    /// Resolves rules using the document store and an existing transaction.
    /// </summary>
    public TaxResolver(SqlStore Store, DbTransaction Transaction)
    {
        fStore = Store;
        fTransaction = Transaction;
    }

    // ● public
    /// <summary>
    /// Resolves the applicable tax rules and calculates the tax result.
    /// </summary>
    public TaxResult Resolve(TaxResolveArgs Args)
    {
        if (Args == null)
            throw new ArgumentNullException(nameof(Args));

        TaxResult Result = new();
        if (Args.TaxableAmount == 0
            || string.IsNullOrWhiteSpace(Args.TaxBusinessGroupId)
            || string.IsNullOrWhiteSpace(Args.TaxProductGroupId))
            return Result;

        DateTime TradeDate = Args.TradeDate == DateTime.MinValue ? DateTime.Today : Args.TradeDate;

        using (DataTable tblJurisdictions = LoadJurisdictions())
        using (DataTable tblRules = LoadRules(Args, TradeDate))
        {
            DataRow OriginRow = ResolveJurisdiction(tblJurisdictions, Args.OriginTaxJurisdictionId, Args.OriginAddress);
            DataRow DestinationRow = ResolveJurisdiction(tblJurisdictions, Args.DestinationTaxJurisdictionId, Args.DestinationAddress);
            List<string> OriginPath = GetJurisdictionPath(tblJurisdictions, OriginRow);
            List<string> DestinationPath = GetJurisdictionPath(tblJurisdictions, DestinationRow);
            List<DataRow> RuleRows = SelectRules(tblRules.Rows.Cast<DataRow>()
                .Where(Row => IsRuleMatch(Row, tblJurisdictions, OriginRow, DestinationRow, OriginPath, DestinationPath)));

            Result.OriginTaxJurisdictionId = OriginRow?.Field<string>("Id") ?? "";
            Result.DestinationTaxJurisdictionId = DestinationRow?.Field<string>("Id") ?? "";

            decimal PreviousTaxAmount = 0;
            int SequenceNo = 0;
            foreach (DataRow RuleRow in RuleRows)
            {
                TaxComponent Component = CalculateComponent(RuleRow, Result.OriginTaxJurisdictionId, Result.DestinationTaxJurisdictionId, Args.TaxableAmount, PreviousTaxAmount, ++SequenceNo);
                Result.Components.Add(Component);
                PreviousTaxAmount += Component.TaxAmount;
            }

            Result.TaxAmount = RoundAmount(Result.Components.Sum(Component => Component.TaxAmount));
            Result.TaxPercent = Args.TaxableAmount != 0
                ? RoundAmount(Result.TaxAmount * 100 / Args.TaxableAmount)
                : 0;
            Result.IsExempt = Result.Components.Count > 0 && Result.Components.All(Component => Component.IsExempt);
            Result.IsReverseCharge = Result.Components.Any(Component => Component.IsReverseCharge);

            return Result;
        }
    }
}
