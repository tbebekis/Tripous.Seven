namespace MiniErp.Lib;

public static partial class AppSettings
{
    // ● private
    /// <summary>
    /// Registers independent price and tax resolver classes for sales and purchases.
    /// </summary>
    static void RegisterResolverSettings()
    {
        RegisterResolverSetting("Sales", "PriceResolverClassName", "Price Resolver Class", typeof(SalesPriceResolver));
        RegisterResolverSetting("Purchases", "PriceResolverClassName", "Price Resolver Class", typeof(PurchasePriceResolver));
        RegisterResolverSetting("Sales", "TaxResolverClassName", "Tax Resolver Class", typeof(TaxResolver));
        RegisterResolverSetting("Purchases", "TaxResolverClassName", "Tax Resolver Class", typeof(TaxResolver));
    }
    /// <summary>
    /// Adds an administrator-managed resolver class with an application default.
    /// </summary>
    static void RegisterResolverSetting(string Group, string Name, string Title, Type DefaultType)
    {
        ConfigPropertyDef Definition = DataRegistry.AddConfigProperty($"{Group}.{Name}");
        Definition.TitleKey = Title;
        Definition.GroupName = Group;
        Definition.Kind = ConfigValueKind.String;
        Definition.Scopes = ConfigScopeFlags.System;
        Definition.DefaultValue = DefaultType.FullName;
    }
    /// <summary>
    /// Returns the contract implemented by a configurable resolver.
    /// </summary>
    static Type GetResolverContract(string Name)
    {
        return Name switch
        {
            "Sales.PriceResolverClassName" or "Purchases.PriceResolverClassName" => typeof(IPriceResolver),
            "Sales.TaxResolverClassName" or "Purchases.TaxResolverClassName" => typeof(ITaxResolver),
            _ => null,
        };
    }
    /// <summary>
    /// Resolves the constructor for a concrete resolver that accepts the document store.
    /// </summary>
    static System.Reflection.ConstructorInfo GetResolverConstructor(string ClassName, Type Contract, string Setting)
    {
        Type ResolverType = string.IsNullOrWhiteSpace(ClassName) ? null : TypeStore.Find(ClassName.Trim());
        if (ResolverType == null || ResolverType.IsAbstract || ResolverType.ContainsGenericParameters
            || !Contract.IsAssignableFrom(ResolverType)
            || ResolverType.GetConstructor([typeof(SqlStore)]) is not { } Constructor)
        {
            throw new ArgumentException($"{Setting} must identify a concrete {Contract.Name} class with a public SqlStore constructor.");
        }

        return Constructor;
    }

    // ● internal
    /// <summary>
    /// Creates the configured resolver using the same store as the document.
    /// </summary>
    static internal T CreateResolver<T>(string Name, UserContext Context, SqlStore Store) where T : class
    {
        string ClassName = Config.GetValue(Name, Context, Store);
        return (T)GetResolverConstructor(ClassName, typeof(T), Name).Invoke([Store]);
    }
}
