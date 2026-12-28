namespace MiniErp.Lib;

/// <summary>
/// Moves commercial unit defaults from alternate unit rows to the product.
/// </summary>
public partial class SchemaVersion2
{
    readonly SqlProvider fProvider;

    // ● private
    /// <summary>
    /// Matches the identifier casing of the unquoted legacy DDL.
    /// </summary>
    string StorageName(string Name)
    {
        return fProvider switch
        {
            SqlProviderPostgreSql => Name.ToLowerInvariant(),
            SqlProviderOracle or SqlProviderFirebird => Name.ToUpperInvariant(),
            _ => Name
        };
    }

    // ● constructor
    /// <summary>
    /// Creates the migration for the configured database provider.
    /// </summary>
    public SchemaVersion2(SqlProvider Provider)
    {
        fProvider = Provider;
    }

    // ● private
    /// <summary>
    /// Adds and populates the new fields before dropping the legacy flags.
    /// </summary>
    void RegisterCommercialUnitDefaults(SchemaVersion Version)
    {
        // Firebird must commit the new columns before the UPDATE can reference them.
        List<string> AddColumns = fProvider is SqlProviderFirebird ? Version.Statements : Version.StatementsAfter;
        foreach ((string Field, string Flag) in new[]
                 {
                     ("SalesUnitOfMeasureId", "IsSalesDefault"),
                     ("PurchaseUnitOfMeasureId", "IsPurchaseDefault")
                 })
        {
            AddColumns.Add(fProvider.AddColumnSql(StorageName("Product"), $"{fProvider.QuoteName(StorageName(Field))} @NVARCHAR(40) @NULL"));
            Version.StatementsAfter.Add($@"
update Product
set {Field} = (
    select U.UnitId
    from ProductUnitOfMeasure U
    where U.Id = (
        select min(D.Id)
        from ProductUnitOfMeasure D
        where D.ProductId = Product.Id and (D.{Flag} is not null and D.{Flag} <> 0) and (D.IsActive is not null and D.IsActive <> 0) and D.Ratio > 0
    )
)");
            if (fProvider is SqlProviderMsSql)
            {
                Version.StatementsAfter.Add(fProvider.DropColumnDefaultSql("ProductUnitOfMeasure", Flag));
            }
            Version.StatementsAfter.Add(fProvider.DropColumnSql(StorageName("ProductUnitOfMeasure"), StorageName(Flag)));
        }
    }
}
