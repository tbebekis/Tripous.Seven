namespace MiniErp.WebApp;

/// <summary>
/// Carries the database properties entered during local web setup.
/// </summary>
public sealed class DatabaseConnectionForm
{
    /// <summary>
    /// Builds a connection from the selected provider's supported properties.
    /// </summary>
    internal DbConnectionInfo BuildConnection(bool ForPreview = false)
    {
        if (ServerType == null || !Enum.IsDefined(ServerType.Value) || CommandTimeoutSeconds is < 0)
        {
            throw new ArgumentException("Choose a database provider and enter a valid command timeout.");
        }

        DbConAdapter Adapter = DbConAdapters.Get(ServerType.Value);
        List<DbConProp> Values = [];
        foreach (DbConPropDef Definition in Adapter.PropDefs)
        {
            Properties.TryGetValue(Definition.PropType, out string Value);
            if (Definition.PropType != DbConPropType.Password)
            {
                Value = Value?.Trim();
            }
            if (string.IsNullOrEmpty(Value))
            {
                if (!ForPreview && Definition.IsRequired)
                {
                    throw new ArgumentException(Definition.Label + " is required.");
                }
                continue;
            }

            if (ForPreview && Definition.PropType == DbConPropType.Password)
            {
                Value = "********";
            }

            Values.Add(new DbConProp { PropType = Definition.PropType, Value = Value });
        }

        if (ServerType == DbServerType.Sqlite)
        {
            Values.Add(new DbConProp { PropType = DbConPropType.Other, Keyword = "Foreign Keys", Value = "True" });
        }

        return new DbConnectionInfo
        {
            Name = DbConfig.DefaultConnectionName,
            DbServerType = ServerType.Value,
            ConnectionString = Adapter.Construct(Values),
            CommandTimeoutSeconds = CommandTimeoutSeconds ?? Db.Settings.DefaultCommandTimeoutSeconds,
        };
    }

    /// <summary>
    /// Gets or sets the selected database provider.
    /// </summary>
    public DbServerType? ServerType { get; set; }
    /// <summary>
    /// Gets or sets the provider's logical connection property values.
    /// </summary>
    public Dictionary<DbConPropType, string> Properties { get; set; } = [];
    /// <summary>
    /// Gets or sets the command timeout in seconds.
    /// </summary>
    public int? CommandTimeoutSeconds { get; set; }
}
