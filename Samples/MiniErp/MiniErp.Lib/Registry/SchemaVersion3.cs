namespace MiniErp.Lib;

/// <summary>
/// Moves commercial unit defaults from alternate unit rows to the product.
/// </summary>
public sealed class SchemaVersion3 : SchemaVersionDef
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
    public SchemaVersion3(SqlProvider Provider)
    {
        fProvider = Provider;
    }

    // ● protected
    /// <summary>
    /// Adds and populates the new fields before dropping the legacy flags.
    /// </summary>
    protected override void RegisterInternal(SchemaVersion Version)
    {
        foreach ((string Field, string Flag) in new[]
                 {
                     ("SalesUnitOfMeasureId", "IsSalesDefault"),
                     ("PurchaseUnitOfMeasureId", "IsPurchaseDefault")
                 })
        {
            Version.StatementsAfter.Add(fProvider.AddColumnSql(StorageName("Product"), $"{fProvider.QuoteName(StorageName(Field))} @NVARCHAR(40) @NULL"));
            Version.StatementsAfter.Add($@"
update Product
set {Field} = (
    select U.UnitId
    from ProductUnitOfMeasure U
    where U.Id = (
        select min(D.Id)
        from ProductUnitOfMeasure D
        where D.ProductId = Product.Id and D.{Flag} = 1 and D.IsActive = 1 and D.Ratio > 0
    )
)");
            if (fProvider is SqlProviderMsSql)
            {
                Version.StatementsAfter.Add(fProvider.DropColumnDefaultSql("ProductUnitOfMeasure", Flag));
            }
            Version.StatementsAfter.Add(fProvider.DropColumnSql(StorageName("ProductUnitOfMeasure"), StorageName(Flag)));
        }
    }

    // ● properties
    /// <summary>
    /// Gets the schema version number.
    /// </summary>
    public override int VersionNumber => 3;
}
