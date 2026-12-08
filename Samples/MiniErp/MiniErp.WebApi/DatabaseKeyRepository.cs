namespace MiniErp.WebApi;

/// <summary>
/// Stores the Data Protection key ring in the MiniErp database.
/// </summary>
internal sealed class DatabaseKeyRepository : IXmlRepository
{
    // ● private fields
    readonly DbConnectionInfo fConnection;

    // ● constructor
    /// <summary>
    /// Stores the MiniErp database used by the key repository.
    /// </summary>
    public DatabaseKeyRepository(DbConnectionInfo Connection)
    {
        fConnection = Connection;
    }

    // ● public
    /// <summary>
    /// Returns the key ring XML entries for ASP.NET Core Data Protection.
    /// </summary>
    public IReadOnlyCollection<XElement> GetAllElements()
    {
        SqlStore Store = new(fConnection);
        using (SqlTransactionContext Context = Store.BeginTransactionContext())
        using (DbCommand Command = fConnection.GetSqlProvider().CreateCommand(Context.Transaction,
            "select Xml from DataProtectionKey", new SqlParams(), fConnection.CommandTimeoutSeconds))
        using (DbDataReader Reader = Command.ExecuteReader())
        {
            List<XElement> Elements = [];
            while (Reader.Read())
                Elements.Add(XElement.Parse(Reader.GetString(0)));
            return Elements;
        }
    }
    /// <summary>
    /// Appends an XML entry without passing key material through SQL diagnostics.
    /// </summary>
    public void StoreElement(XElement Element, string FriendlyName)
    {
        SqlStore Store = new(fConnection);
        SqlParams Params = new SqlParams().Add("Id", Guid.NewGuid().ToString()).Add("FriendlyName", FriendlyName)
            .Add("Xml", Element.ToString(SaveOptions.DisableFormatting));
        using (SqlTransactionContext Context = Store.BeginTransactionContext())
        {
            using (DbCommand Command = fConnection.GetSqlProvider().CreateCommand(Context.Transaction,
                "insert into DataProtectionKey (Id, FriendlyName, Xml) values (:Id, :FriendlyName, :Xml)",
                Params, fConnection.CommandTimeoutSeconds))
            {
                Command.ExecuteNonQuery();
            }
            Context.Commit();
        }
    }
}
