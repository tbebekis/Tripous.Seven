/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Tests;

/// <summary>
/// Tests SQLite SELECT execution through a SQL store.
/// </summary>
public class SqlStoreTests
{
    // ● private
    /// <summary>
    /// Checks the complete ordered result, including repeated values and identical rows.
    /// </summary>
    static void CheckRows(DataTable tblResult, string[] Expected)
    {
        Assert.Equal(Expected.Length, tblResult.Rows.Count);
        Assert.Equal(Expected, tblResult.Rows.Cast<DataRow>().Select(Row => $"{Row[0]}:{Row[1]}").ToArray());
        Assert.Empty(tblResult.PrimaryKey);
        Assert.False(tblResult.Columns[0].Unique);
        foreach (DataRow Row in tblResult.Rows)
        {
            Assert.Equal(DataRowState.Unchanged, Row.RowState);
        }
    }

    // ● public
    /// <summary>
    /// A source key need not identify a result row. Set TRIPOUS_SELECT_PROVIDER and
    /// TRIPOUS_SELECT_CONNECTION to run against a disposable test database instead of SQLite.
    /// </summary>
    [Theory]
    [InlineData("Composite")]
    [InlineData("Unique")]
    [InlineData("Join")]
    [InlineData("Union")]
    public void SelectPreservesRepeatedKeys(string Scenario)
    {
        string Name = "TP" + Guid.NewGuid().ToString("N")[..12];
        string FilePath = Path.Combine(Path.GetTempPath(), Name + ".db");
        string Provider = Environment.GetEnvironmentVariable("TRIPOUS_SELECT_PROVIDER");
        DbServerType Server = string.IsNullOrEmpty(Provider) ? DbServerType.Sqlite : Enum.Parse<DbServerType>(Provider);
        SqlStore Store = new(new DbConnectionInfo
        {
            DbServerType = Server,
            ConnectionString = Server == DbServerType.Sqlite ? $"Data Source={FilePath};Pooling=False"
                : Environment.GetEnvironmentVariable("TRIPOUS_SELECT_CONNECTION") ?? throw new InvalidOperationException("Missing test connection.")
        });
        string Parent = Name + "P";
        string Child = Name + "C";
        Stack<string> Created = new();
        try
        {
            Store.ExecSql($"create table {Parent} (Id integer not null primary key, Title varchar(10))");
            Created.Push(Parent);
            string Constraint = Scenario == "Unique" ? "unique" : "primary key";
            Store.ExecSql($@"
create table {Child} (
    K1 integer not null,
    K2 integer not null,
    Title varchar(10),
    {Constraint} (K1, K2)
)");
            Created.Push(Child);
            Store.ExecSql(new[]
            {
                $"insert into {Parent} values (1, 'A')",
                $"insert into {Parent} values (2, 'B')",
                $"insert into {Child} values (1, 1, 'X')",
                $"insert into {Child} values (1, 2, 'Y')",
                $"insert into {Child} values (2, 1, 'Z')"
            });
            string Sql = Scenario switch
            {
                "Composite" => $"select K1, Title from {Child} order by K1, K2",
                "Unique" => $"select K1, K2 from {Child} order by K1, K2",
                "Join" => $@"
select p.Id, c.Title
from {Parent} p
join {Child} c on c.K1 = p.Id
order by p.Id, c.K2",
                "Union" => $@"
select Id, Title from {Parent}
union all
select Id, Title from {Parent}
order by 1",
                _ => throw new ArgumentOutOfRangeException(nameof(Scenario))
            };
            string[] Expected = Scenario switch
            {
                "Union" => ["1:A", "1:A", "2:B", "2:B"],
                "Unique" => ["1:1", "1:2", "2:1"],
                _ => ["1:X", "1:Y", "2:Z"]
            };
            using (DataTable tblResult = Store.Select(Sql))
            {
                CheckRows(tblResult, Expected);
            }
            using (MemTable tblList = new("List"))
            {
                using (MemTable tblItem = new("Item"))
                {
                    TableSet Set = new(Store, tblList, tblItem);
                    for (int Pass = 0; Pass < 2; Pass++)
                    {
                        TableSetResult Loaded = Set.ListSelect(Sql, new SqlParams());
                        Assert.Null(Loaded.Exception);
                        CheckRows(tblList, Expected);
                    }
                }
            }
        }
        finally
        {
            if (Server == DbServerType.Sqlite)
            {
                File.Delete(FilePath);
            }
            else
            {
                foreach (string TableName in Created)
                {
                    Store.ExecSql($"drop table {TableName}");
                }
            }
        }
    }

    /// <summary>
    /// SQLite lists learn expression types from data and preserve them when a search returns no rows.
    /// </summary>
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void ListSelectHandlesEmptySqliteExpressionResults(bool EmptyFirst, bool NullFirst)
    {
        string FilePath = Path.Combine(Path.GetTempPath(), $"tripous-{Guid.NewGuid():N}.db");
        try
        {
            SqlStore Store = new(new DbConnectionInfo { ConnectionString = $"Data Source={FilePath};Pooling=False" });
            Store.ExecSql(new[] { "CREATE TABLE ListData (Id INTEGER PRIMARY KEY, Payload BLOB)",
                "INSERT INTO ListData (Id, Payload) VALUES (1, X'01'), (2, X'02')" });

            using (MemTable tblList = new("List"))
            using (MemTable tblItem = new("Item"))
            {
                TableSet Set = new(Store, tblList, tblItem);
                const string Query = @"
select Id, case when :NullFirst = 0 or Id = 2 then 'Posted' end as State, Payload
from ListData
where :IncludeRows = 1
order by Id";
                if (EmptyFirst)
                {
                    Assert.Equal(0, Set.ListSelect(Query, new SqlParams().Add("IncludeRows", 0).Add("NullFirst", NullFirst ? 1 : 0)).RowCount);
                    Assert.Equal(typeof(object), tblList.Columns["State"].DataType);
                    Assert.Equal(typeof(byte[]), tblList.Columns["Payload"].DataType);
                }

                for (int Pass = 0; Pass < 2; Pass++)
                {
                    TableSetResult Loaded = Set.ListSelect(Query, new SqlParams().Add("IncludeRows", 1).Add("NullFirst", NullFirst ? 1 : 0));
                    Assert.Null(Loaded.Exception);
                    Assert.Equal(2, Loaded.RowCount);
                    Assert.Equal(typeof(string), tblList.Columns["State"].DataType);
                    Assert.Equal(NullFirst ? DBNull.Value : (object)"Posted", tblList.Rows[0]["State"]);
                    Assert.Equal("Posted", tblList.Rows[1]["State"]);
                    Assert.IsType<byte[]>(tblList.Rows[1]["Payload"]);

                    TableSetResult Empty = Set.ListSelect(Query, new SqlParams().Add("IncludeRows", 0).Add("NullFirst", NullFirst ? 1 : 0));
                    Assert.Null(Empty.Exception);
                    Assert.Equal(0, Empty.RowCount);
                    Assert.Empty(tblList.Rows);
                    Assert.Equal(typeof(string), tblList.Columns["State"].DataType);
                    Assert.Equal(typeof(byte[]), tblList.Columns["Payload"].DataType);
                }
            }
        }
        finally
        {
            File.Delete(FilePath);
        }
    }

    /// <summary>
    /// SQL lists commit together and callback failures roll back earlier statements.
    /// </summary>
    [Fact]
    public void ExecSqlListAndCallbackShareOneTransaction()
    {
        string FilePath = Path.Combine(Path.GetTempPath(), $"tripous-{Guid.NewGuid():N}.db");
        try
        {
            SqlStore Store = new(new DbConnectionInfo { ConnectionString = $"Data Source={FilePath};Pooling=False" });
            Store.ExecSql(new[] { "CREATE TABLE Counter (Id INTEGER PRIMARY KEY)", "INSERT INTO Counter VALUES (1)" });
            Assert.Throws<SqliteException>(() => Store.ExecSql(new[] { "INSERT INTO Counter VALUES (2)", "INSERT INTO Counter VALUES (1)" }));
            Assert.Equal(1, Store.IntegerResult("SELECT COUNT(*) FROM Counter", -1));

            InvalidOperationException Failure = new("Callback failed.");
            Assert.Same(Failure, Assert.Throws<InvalidOperationException>(() => Store.ExecSql(Transaction =>
            {
                Store.ExecSql(Transaction, "INSERT INTO Counter VALUES (2)");
                Assert.Equal(2, Store.IntegerResult(Transaction, "SELECT COUNT(*) FROM Counter", -1));
                throw Failure;
            })));
            Assert.Equal(1, Store.IntegerResult("SELECT COUNT(*) FROM Counter", -1));
        }
        finally
        {
            File.Delete(FilePath);
        }
    }

    /// <summary>
    /// Result helpers distinguish empty rows, SQL NULLs and integers outside the Int32 range.
    /// </summary>
    [Fact]
    public void ResultHelpersReturnFirstResultOrDefault()
    {
        SqlStore Store = new(new DbConnectionInfo { ConnectionString = "Data Source=:memory:" });
        Assert.Null(Store.SelectResults("SELECT 42 WHERE 1 = 0"));
        Assert.Same(DBNull.Value, Store.SelectResult("SELECT NULL"));
        Assert.Equal(7, Store.SelectResult("SELECT 42 WHERE 1 = 0", 7));
        Assert.Equal(7, Store.IntegerResult("SELECT 2147483648", 7));
        Assert.Equal(2147483648L, Store.Int64Result("SELECT 2147483648", 7));

        using (SqlTransactionContext Context = Store.BeginTransactionContext())
        {
            SqlParams Params = new SqlParams().Add("Value", 42);
            DataRow Row = Store.SelectResults(Context.Transaction, "SELECT :Value AS Result UNION ALL SELECT 43", Params);
            Assert.Equal(42L, Row["Result"]);
            Assert.Equal(42, Store.IntegerResult(Context.Transaction, "SELECT :Value", 7, Params));
            Context.Rollback();
        }
    }

    /// <summary>
    /// The store uses the supplied settings and supports named parameter inputs.
    /// </summary>
    [Fact]
    public void SelectUsesSuppliedSettingsAndParameters()
    {
        string PathName = Path.Combine(Path.GetTempPath(), $"tripous-{Guid.NewGuid():N}.db");
        try
        {
            var Info = new DbConnectionInfo { ConnectionString = $"Data Source={PathName};Pooling=False" };
            var Store = new SqlStore(Info);
            DataTable Result = Store.Select("SELECT :Value AS Result", new Dictionary<string, object> { ["Value"] = 42 });
            Assert.Equal(42L, Result.Rows[0]["Result"]);
            Assert.Equal(DataRowState.Unchanged, Result.Rows[0].RowState);

            var Source = new DataTable();
            Source.Columns.Add("Value", typeof(long));
            Source.Rows.Add  (99L);
            Result = Store.Select("SELECT :Value AS Result", Source.Rows[0]);
            Assert.Equal(99L, Result.Rows[0]["Result"]);
            Assert.Equal(1L, Store.Select("SELECT 1 AS Result").Rows[0]["Result"]);
            Info.ConnectionString = "Data Source=:memory:";
            Assert.Equal("", Store.Select("PRAGMA database_list").Rows[0]["file"]);
        }
        finally
        {
            if (File.Exists(PathName))
                File.Delete(PathName);
        }
    }
    /// <summary>
    /// SelectTo replaces rows and observes changes in the caller's transaction.
    /// </summary>
    [Fact]
    public void SelectToUsesCallerTransaction()
    {
        string PathName = Path.Combine(Path.GetTempPath(), $"tripous-{Guid.NewGuid():N}.db");
        try
        {
            var Store = new SqlStore(new DbConnectionInfo { ConnectionString = $"Data Source={PathName};Pooling=False" });
            using (var Context = Store.BeginTransactionContext())
            {
                using (DbCommand Command = Context.Connection.CreateCommand())
                {
                    Command.Transaction = Context.Transaction;
                    Command.CommandText = "CREATE TABLE Items (Id INTEGER); INSERT INTO Items VALUES (3)";
                    Command.ExecuteNonQuery();
                }
                DataTable Table = new();
                Table.Columns.Add("Id", typeof(long));
                Table.Rows.Add(99L);
                int Count = Store.SelectTo(Context.Transaction, Table, "SELECT Id FROM Items WHERE Id = :Id", 30, new SqlParams().Add("Id", 3));
                Assert.Equal(1, Count);
                Assert.Equal(3L, Table.Rows[0]["Id"]);
                Assert.Equal(DataRowState.Unchanged, Table.Rows[0].RowState);
                Assert.True(Context.IsActive);
                Context.Rollback();
            }
            Assert.Equal(0L, Store.Select("SELECT COUNT(*) AS Total FROM sqlite_master WHERE name = 'Items'").Rows[0]["Total"]);
        }
        finally
        {
            if (File.Exists(PathName))
                File.Delete(PathName);
        }
    }
    /// <summary>
    /// Store-owned statements commit and caller-owned transactions can roll back.
    /// </summary>
    [Fact]
    public void ExecSqlCommitsAndSupportsRollback()
    {
        string PathName = Path.Combine(Path.GetTempPath(), $"tripous-{Guid.NewGuid():N}.db");
        try
        {
            var Store = new SqlStore(new DbConnectionInfo { ConnectionString = $"Data Source={PathName};Pooling=False" });
            Store.ExecSql("CREATE TABLE Items (Id INTEGER PRIMARY KEY)");
            Assert.Equal(1, Store.ExecSql("INSERT INTO Items VALUES (:Id)", new SqlParams().Add("Id", 1)));
            using (var Context = Store.BeginTransactionContext())
            {
                Assert.Equal(1, Store.ExecSql(Context.Transaction, "INSERT INTO Items VALUES (:Id)", 30, new Dictionary<string, object> { ["Id"] = 2 }));
                Context.Rollback();
            }
            Assert.Equal(1L, Store.Select("SELECT COUNT(*) AS Total FROM Items").Rows[0]["Total"]);
        }
        finally
        {
            if (File.Exists(PathName))
                File.Delete(PathName);
        }
    }
    /// <summary>
    /// Executes a portable CREATE TABLE through the SQLite provider.
    /// </summary>
    [Fact]
    public void CreatesTableWithTypeTokens()
    {
        string PathName = Path.Combine(Path.GetTempPath(), $"tripous-types-{Guid.NewGuid():N}.db");
        try
        {
            var Store = new SqlStore(new DbConnectionInfo { ConnectionString = $"Data Source={PathName};Pooling=False" });
            Store.CreateTable("CREATE TABLE Items (Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY, Active @BOOL @NOT_NULL, Notes @NBLOB_TEXT @NULL)");
            Store.ExecSql("INSERT INTO Items (Id, Active, Notes) VALUES (:Id, :Active, :Notes)", new SqlParams().Add("Id", "A").Add("Active", true).Add("Notes", null));
            Assert.Equal("A", Store.Select("SELECT Id FROM Items").Rows[0]["Id"]);
        }
        finally
        {
            if (File.Exists(PathName))
                File.Delete(PathName);
        }
    }
    /// <summary>
    /// LastId reads the generated SQLite row ID on the same transaction connection.
    /// </summary>
    [Fact]
    public void LastIdUsesTransactionConnection()
    {
        string FilePath = Path.Combine(Path.GetTempPath(), $"tripous-id-{Guid.NewGuid():N}.db");
        try
        {
            SqlStore Store = new(new DbConnectionInfo { ConnectionString = $"Data Source={FilePath};Pooling=False" });
            Store.ExecSql("CREATE TABLE Items (Id INTEGER PRIMARY KEY, Name TEXT)");
            using (SqlTransactionContext Context = Store.BeginTransactionContext())
            {
                Store.ExecSql(Context.Transaction, "INSERT INTO Items (Name) VALUES (:Name)", new SqlParams().Add("Name", "first"));
                Assert.Equal(1L, Store.LastId(Context.Transaction, "Items"));
                Store.ExecSql(Context.Transaction, "INSERT INTO Items (Name) VALUES (:Name)", new SqlParams().Add("Name", "second"));
                Assert.Equal(2L, Store.LastId(Context.Transaction, "Items"));
                Assert.Throws<NotSupportedException>(() => Store.NextId(Context.Transaction, "Items"));
                Context.Rollback();
            }
            Assert.Equal(0L, Store.Select("SELECT COUNT(*) AS Total FROM Items").Rows[0]["Total"]);
        }
        finally
        {
            if (File.Exists(FilePath))
                File.Delete(FilePath);
        }
    }
}
