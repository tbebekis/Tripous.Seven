namespace RegBuilder.Lib;

/// <summary>
/// Describes a table discovered in a RegBuilder schema script.
/// </summary>
public sealed class SchemaTable
{
    /// <summary>
    /// Stores the parsed table identity, SQL and table tree information.
    /// </summary>
    internal SchemaTable(string Name, string Sql, bool IsReference, IReadOnlyList<string> Modules,
        string MasterTableName, IReadOnlyList<string> ReferencedTables,
        IReadOnlyList<NumberSeries> NumberSeries, IReadOnlyList<SchemaColumn> Columns,
        IReadOnlyList<SchemaModule> ModuleDefinitions, string FieldGroups, string MasterFieldName, bool IsOneToOne, bool? IsLookup, bool IsReadOnly)
    {
        this.Name = Name;
        this.Sql = Sql;
        this.IsReference = IsReference;
        this.Modules = Modules;
        this.MasterTableName = MasterTableName;
        this.ReferencedTables = ReferencedTables;
        this.NumberSeries = NumberSeries;
        this.Columns = Columns;
        this.ModuleDefinitions = ModuleDefinitions;
        this.FieldGroups = FieldGroups;
        this.MasterFieldName = MasterFieldName;
        this.IsOneToOne = IsOneToOne;
        this.IsLookup = IsLookup;
        this.IsReadOnly = IsReadOnly;
    }

    /// <summary>The resolved SQL table name.</summary>
    public string Name { get; }

    /// <summary>The input CREATE TABLE statement, including any table-name placeholders.</summary>
    public string Sql { get; }

    /// <summary>Whether the table is supplied by another schema.</summary>
    public bool IsReference { get; }

    /// <summary>The modules rooted at this table.</summary>
    public IReadOnlyList<string> Modules { get; }

    /// <summary>The name of the immediate master, or null for a table without one.</summary>
    public string MasterTableName { get; }

    /// <summary>The tables targeted by this table's foreign keys.</summary>
    public IReadOnlyList<string> ReferencedTables { get; }

    /// <summary>The columns declared by this table in source order.</summary>
    public IReadOnlyList<SchemaColumn> Columns { get; }

    /// <summary>The series declared by the modules and fields of this table.</summary>
    internal IReadOnlyList<NumberSeries> NumberSeries { get; }

    /// <summary>The module header blocks rooted at this table.</summary>
    internal IReadOnlyList<SchemaModule> ModuleDefinitions { get; }

    /// <summary>The declared order of item field groups.</summary>
    internal string FieldGroups { get; }

    /// <summary>The detail column that identifies its master row.</summary>
    internal string MasterFieldName { get; }

    /// <summary>Whether this is a single-row detail.</summary>
    internal bool IsOneToOne { get; }

    /// <summary>The optional override for registering this table as a lookup.</summary>
    internal bool? IsLookup { get; }

    /// <summary>Whether the generated form should be read-only.</summary>
    internal bool IsReadOnly { get; }
}
