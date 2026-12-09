namespace RegBuilder.Lib;

/// <summary>
/// Describes a column and the metadata resolved for it.
/// </summary>
public sealed class SchemaColumn
{
    /// <summary>
    /// Creates a column identified by its SQL name.
    /// </summary>
    internal SchemaColumn(string Name)
    {
        this.Name = Name;
    }

    /// <summary>The SQL column name.</summary>
    public string Name { get; }

    /// <summary>The qualified snapshot source, when supplied.</summary>
    public string SnapshotOf { get; internal set; }

    /// <summary>The native SQL type token and its optional dimensions.</summary>
    internal string TypeSql { get; set; }

    /// <summary>Whether the input declares an inline primary key.</summary>
    internal bool IsPrimaryKey { get; set; }

    /// <summary>Whether the input permits a null column value.</summary>
    internal bool IsNullable { get; set; }

    /// <summary>The input SQL default for simple literal values.</summary>
    internal string DefaultValue { get; set; }

    /// <summary>The metadata entries declared after the field.</summary>
    internal List<string> Metadata { get; } = [];

    /// <summary>The table and column referenced by a single-column foreign key.</summary>
    internal (string Table, string Key)? ForeignKey { get; set; }

}
