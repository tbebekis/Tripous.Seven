using System.Data.Common;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Tripous.Data;

namespace Samples.SharedWebLib;

/// <summary>
/// Stores the Data Protection key ring in the application database.
/// </summary>
public sealed class DatabaseKeyRepository : IXmlRepository
{
    // ● private fields
    readonly Func<DbConnectionInfo> fGetReadyConnection;

    // ● constructor
    /// <summary>
    /// Resolves the host connection lazily so initial setup can finish before the first key is read.
    /// </summary>
    public DatabaseKeyRepository(Func<DbConnectionInfo> GetReadyConnection)
    {
        ArgumentNullException.ThrowIfNull(GetReadyConnection);
        fGetReadyConnection = GetReadyConnection;
    }

    // ● public
    /// <summary>
    /// Returns the key ring XML entries for ASP.NET Core Data Protection.
    /// </summary>
    public IReadOnlyCollection<XElement> GetAllElements()
    {
        DbConnectionInfo Connection = fGetReadyConnection()
            ?? throw new InvalidOperationException("The application database is not ready.");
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
        DbConnectionInfo Connection = fGetReadyConnection()
            ?? throw new InvalidOperationException("The application database is not ready.");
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
