namespace MiniErp.Lib;

public static partial class AppSettings
{
    static readonly (string Table, string Title, string Filter, string PreferredCode)[] fCommercialLookups =
    [
        ("Warehouse", "Warehouse", "(IsActive is not null and IsActive <> 0)", ""),
        ("CompanyBranch", "Branch", "(IsActive is not null and IsActive <> 0)", ""),
        ("Currency", "Currency", "1 = 1", "EUR"),
        ("CostCenter", "Cost Center", "(IsActive is not null and IsActive <> 0)", ""),
        ("PaymentMethod", "Payment Method", "(IsActive is not null and IsActive <> 0)", "42"),
        ("PaymentTerm", "Payment Term", "(IsActive is not null and IsActive <> 0)", "NET30"),
        ("PriceListType", "Price List Type", "(IsActive is not null and IsActive <> 0)", "WHOLESALE"),
        ("TaxBusinessGroup", "Tax Business Group", "(IsActive is not null and IsActive <> 0)", "REGISTERED"),
    ];

    /// <summary>
    /// Registers the default selectors and initial quantity for the two commercial families.
    /// </summary>
    static void RegisterCommercialDefaults()
    {
        foreach (var Field in fCommercialLookups)
        {
            LookupDef Lookup = DataRegistry.AddLookup("CommercialDefault" + Field.Table);
            Lookup.SqlText = $"select Id, Name from {Field.Table} where {Field.Filter} order by Code";
            Lookup.ValueField = "Id";
            Lookup.DisplayField = "Name";

            foreach (string Group in new[] { "Sales", "Purchases" })
            {
                RegisterDefaultLookup($"{Group}.Default{Field.Table}", Group, "Default " + Field.Title, Lookup.Name);
            }
        }

        LookupDef Jurisdictions = DataRegistry.AddLookup("CommercialDefaultTaxJurisdiction");
        Jurisdictions.SqlText = @"
select Id, Name
from TaxJurisdiction
where (IsActive is not null and IsActive <> 0)
order by Code";
        Jurisdictions.ValueField = "Id";
        Jurisdictions.DisplayField = "Name";
        foreach (string Group in new[] { "Sales", "Purchases" })
        {
            RegisterDefaultLookup($"{Group}.DefaultOriginTaxJurisdiction", Group, "Default Origin Tax Jurisdiction", Jurisdictions.Name);
            RegisterDefaultLookup($"{Group}.DefaultDestinationTaxJurisdiction", Group, "Default Destination Tax Jurisdiction", Jurisdictions.Name);
        }

        RegisterDefaultLookup(DefaultFinancePaymentMethod, "Finance", "Default Payment Method", "CommercialDefaultPaymentMethod");
        LookupDef Banks = DataRegistry.AddLookup("FinanceDefaultCompanyBankAccount");
        Banks.SqlText = @"
select Id, Name
from CompanyBankAccount
where (IsActive is not null and IsActive <> 0)
order by Code";
        Banks.ValueField = "Id";
        Banks.DisplayField = "Name";
        RegisterDefaultLookup(DefaultFinanceBankAccount, "Finance", "Default Company Bank Account", Banks.Name);

        foreach (string Group in new[] { "Sales", "Purchases" })
        {
            ConfigPropertyDef Definition = DataRegistry.AddConfigProperty($"{Group}.DefaultQuantity");
            Definition.TitleKey = "Default Line Quantity";
            Definition.GroupName = Group;
            Definition.Kind = ConfigValueKind.Decimal;
            Definition.Scopes = ConfigScopeFlags.System;
            Definition.DefaultValue = "1";
        }
    }

    /// <summary>
    /// Registers an optional selector whose empty choice follows the automatic fallback.
    /// </summary>
    static void RegisterDefaultLookup(string Name, string Group, string Title, string LookupName)
    {
        ConfigPropertyDef Definition = DataRegistry.AddConfigProperty(Name);
        Definition.TitleKey = Title;
        Definition.GroupName = Group;
        Definition.Kind = ConfigValueKind.Lookup;
        Definition.TypeName = LookupName;
        Definition.Scopes = ConfigScopeFlags.System;
        Definition.DefaultValue = string.Empty;
    }

    /// <summary>
    /// Identifies an editable selector with an automatic fallback.
    /// </summary>
    static bool IsOptionalDefaultLookup(ConfigPropertyDef Definition)
    {
        return Definition.Kind == ConfigValueKind.Lookup && (Definition.Name is DefaultFinancePaymentMethod or DefaultFinanceBankAccount
            || Definition.Name is "Sales.DefaultOriginTaxJurisdiction" or "Sales.DefaultDestinationTaxJurisdiction"
                or "Purchases.DefaultOriginTaxJurisdiction" or "Purchases.DefaultDestinationTaxJurisdiction"
            || fCommercialLookups.Any(Field => Definition.Name == $"Sales.Default{Field.Table}" || Definition.Name == $"Purchases.Default{Field.Table}"));
    }

    /// <summary>
    /// Identifies the initial line quantity setting.
    /// </summary>
    static bool IsCommercialQuantity(ConfigPropertyDef Definition)
    {
        return Definition.Name is "Sales.DefaultQuantity" or "Purchases.DefaultQuantity";
    }

    /// <summary>
    /// Fills a new draft using the active selections and the TinyERP fallback order.
    /// </summary>
    internal static void ApplyCommercialDefaults(string Group, DataRow Row, UserContext Context, SqlStore Store)
    {
        foreach (var Field in fCommercialLookups)
        {
            string ConfiguredId = Config.GetValue($"{Group}.Default{Field.Table}", Context, Store);
            string PreferredCode = Field.Table == "CostCenter" ? Group.ToUpperInvariant() : Field.PreferredCode;
            string PreferredMatch = Field.Table == "CompanyBranch" ? "(IsPrimary is not null and IsPrimary <> 0)" : "Code = :PreferredCode";
            string Filter = Field.Table == "CompanyBranch"
                ? Field.Filter + " and CompanyId = :CompanyId and (Id = :ConfiguredId or (IsPrimary is not null and IsPrimary <> 0))"
                : Field.Filter;
            SqlParams Args = new SqlParams().Add("ConfiguredId", ConfiguredId);
            if (Field.Table == "CompanyBranch")
            {
                Args.Add("CompanyId", Context?.CompanyId ?? SystemSchema.DefaultCompanyId);
            }
            else
            {
                Args.Add("PreferredCode", PreferredCode);
            }

            string SqlText = $@"
select Id from {Field.Table}
where {Filter}
order by case when Id = :ConfiguredId then 0 when {PreferredMatch} then 1 else 2 end, Code";
            string FieldName = Field.Table == "CompanyBranch" ? "BranchId" : Field.Table + "Id";
            Row[FieldName] = Store.SelectResult(SqlText, DBNull.Value, Args);
        }

        foreach (string Direction in new[] { "Origin", "Destination" })
        {
            string ConfiguredId = Config.GetValue($"{Group}.Default{Direction}TaxJurisdiction", Context, Store);
            Row[Direction + "TaxJurisdictionId"] = Store.SelectResult(@"
select Id from TaxJurisdiction where (IsActive is not null and IsActive <> 0)
order by case when Id = :ConfiguredId then 0 when Code = 'GR' then 1 else 2 end, Code",
                DBNull.Value, new SqlParams().Add("ConfiguredId", ConfiguredId));
        }
    }
}
