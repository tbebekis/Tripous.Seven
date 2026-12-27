namespace MiniErp.WebApi;

/// <summary>
/// Stores the Data Protection key ring in the MiniErp database.
/// </summary>
internal sealed class DatabaseKeyRepository : IXmlRepository
{
    // ● private fields
    readonly AppDb fDatabase;

    // ● constructor
    /// <summary>
    /// Stores the MiniErp database used by the key repository.
    /// </summary>
    public DatabaseKeyRepository(AppDb Database)
    {
        fDatabase = Database;
    }

    // ● public
    /// <summary>
    /// Returns the key ring XML entries for ASP.NET Core Data Protection.
    /// </summary>
    public IReadOnlyCollection<XElement> GetAllElements()
    {
        DbConnectionInfo Connection = fDatabase.GetReadyConnection()
            ?? throw new InvalidOperationException("The Mini ERP database is not ready.");
        SqlStore Store = new(Connection);
        using (SqlTransactionContext Context = Store.BeginTransactionContext())
        {
            using (DbCommand Command = Connection.GetSqlProvider().CreateCommand(Context.Transaction,
                "select Xml from DataProtectionKey", new SqlParams(), Connection.CommandTimeoutSeconds))
            {
                using (DbDataReader Reader = Command.ExecuteReader())
                {
                    List<XElement> Elements = [];
                    while (Reader.Read())
                    {
                        Elements.Add(XElement.Parse(Reader.GetString(0)));
                    }
                    return Elements;
                }
            }
        }
    }
    /// <summary>
    /// Appends an XML entry without passing key material through SQL diagnostics.
    /// </summary>
    public void StoreElement(XElement Element, string FriendlyName)
    {
        DbConnectionInfo Connection = fDatabase.GetReadyConnection()
            ?? throw new InvalidOperationException("The Mini ERP database is not ready.");
        SqlStore Store = new(Connection);
        SqlParams Params = new SqlParams().Add("Id", Guid.NewGuid().ToString()).Add("FriendlyName", FriendlyName)
            .Add("Xml", Element.ToString(SaveOptions.DisableFormatting));
        using (SqlTransactionContext Context = Store.BeginTransactionContext())
        {
            using (DbCommand Command = Connection.GetSqlProvider().CreateCommand(Context.Transaction,
                "insert into DataProtectionKey (Id, FriendlyName, Xml) values (:Id, :FriendlyName, :Xml)",
                Params, Connection.CommandTimeoutSeconds))
            {
                Command.ExecuteNonQuery();
            }
            Context.Commit();
        }
    }
}
