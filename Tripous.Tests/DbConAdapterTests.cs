/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Tests;

/// <summary>
/// Tests parsing and editing connection strings without opening a database connection.
/// </summary>
public class DbConAdapterTests
{
    /// <summary>
    /// Keeps quoted file paths and extra options when updating a SQLite connection.
    /// </summary>
    [Fact]
    public void SqlitePreservesQuotedPathsAndExtraOptions()
    {
        DbConnectionInfo Info = new() { ConnectionString = "Data Source=\"old;test.db\";Pooling=False;Mode=ReadOnly" };
        DbConAdapter Adapter = Info.GetConnectionStringAdapter();
        List<DbConProp> Props = Adapter.Parse(Info.ConnectionString);
        Assert.Equal("old;test.db", Props.GetValue(DbConPropType.Database));
        Props.SetValue(DbConPropType.Database, "new;test.db");
        var Result = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(Adapter.Construct(Props));
        Assert.Equal("new;test.db", Result.DataSource);
        Assert.False(Result.Pooling);
        Assert.Equal(Microsoft.Data.Sqlite.SqliteOpenMode.ReadOnly, Result.Mode);
    }

    /// <summary>
    /// Round-trips the modeled properties of the server adapters, including quoted values.
    /// </summary>
    [Theory]
    [InlineData(DbServerType.MsSql, "Server=db.test,1434;Initial Catalog=Catalog")]
    [InlineData(DbServerType.MySql, "Server=db.test;Port=3307;Database=Catalog")]
    [InlineData(DbServerType.PostgreSql, "Host=db.test;Port=5433;Database=Catalog")]
    [InlineData(DbServerType.Firebird, "DataSource=db.test;Port=3051;Database=Catalog")]
    [InlineData(DbServerType.Oracle, "Data Source=//db.test:1522/Catalog")]
    public void ServerAdaptersRoundTripProperties(DbServerType ServerType, string ConnectionString)
    {
        DbConAdapter Adapter = DbConAdapters.Get(ServerType);
        List<DbConProp> First = Adapter.Parse(ConnectionString + ";Password=\"x;y=z\"");
        Assert.Equal("db.test", First.GetValue(DbConPropType.Server));
        Assert.Equal("Catalog", First.GetValue(DbConPropType.Database));
        Assert.Equal("x;y=z", First.GetValue(DbConPropType.Password));
        List<DbConProp> Second = Adapter.Parse(Adapter.Construct(First));
        foreach (DbConProp Item in First)
            Assert.Equal(Item.Value, Second.GetValue(Item.PropType));
    }
    /// <summary>
    /// Checks the native formats used in saved desktop and web settings without opening a connection.
    /// </summary>
    [Theory]
    [InlineData(DbServerType.Sqlite, "Data Source=[Data]/mini-crm-webapp.db3;Foreign Keys=True")]
    [InlineData(DbServerType.Sqlite, "Data Source=[Data]/mini-erp-webapp.db3;Foreign Keys=True")]
    [InlineData(DbServerType.Sqlite, "Data Source=notes.db3")]
    [InlineData(DbServerType.MsSql, "Data Source=db,1433;Initial Catalog=demo;User Id=test;Password=sample;Integrated Security=False;TrustServerCertificate=True")]
    [InlineData(DbServerType.MySql, "Server=db;Port=3306;Database=demo;Uid=test;Password=sample;SslMode=Required")]
    [InlineData(DbServerType.Firebird, "DataSource=db;Port=3050;Database=demo;User=test;Password=sample;Charset=UTF8")]
    [InlineData(DbServerType.PostgreSql, "Host=db;Port=5432;Database=demo;Username=test;Password=sample;SSL Mode=Prefer")]
    [InlineData(DbServerType.Oracle, "Data Source=//db:1521/demo;User Id=test;Password=sample")]
    public void SavedNativeSettingsKeepDriverMeaning(DbServerType Type, string Text)
    {
        DbConnectionInfo Original = new() { Name = "DEFAULT", DbServerType = Type, ConnectionString = Text };
        string JsonText = Json.Serialize(Original);
        DbConnectionInfo Info = Json.Deserialize<DbConnectionInfo>(JsonText);
        DbConAdapter Adapter = Info.GetConnectionStringAdapter();
        string Native = Info.NativeConnectionString;
        Assert.Equal(Native, Adapter.ToNativeConnectionString(Native));
        SqlProvider Provider = Info.GetSqlProvider();
        var Before = Provider.CreateConnectionStringBuilder(Text);
        var After = Provider.CreateConnectionStringBuilder(Native);
        Assert.True(Before.EquivalentTo(After));
        Assert.Equal(JsonText, Json.Serialize(Info));
    }

    /// <summary>
    /// Compares standard and mixed input against explicit native strings using the installed drivers.
    /// </summary>
    [Theory]
    [InlineData(DbServerType.Sqlite, "Database=demo;Foreign Keys=True", "Filename=demo;Foreign Keys=True", "Data Source=demo;Foreign Keys=True")]
    [InlineData(DbServerType.MsSql, "Server=db;Port=1433;Database=test;UserId=u", "Port=1433;Data Source=db,1433;Database=test;UID=u", "Data Source=db,1433;Initial Catalog=test;User Id=u")]
    [InlineData(DbServerType.PostgreSql, "Server=db;Database=test;UserId=u", "Data Source=db;Database=test;UID=u", "Host=db;Database=test;Username=u")]
    [InlineData(DbServerType.MySql, "Server=db;Database=test;UserId=u", "Host=db;Database=test;User=u", "Server=db;Database=test;Uid=u")]
    [InlineData(DbServerType.Firebird, "Server=db;Database=test;UserId=u", "Data Source=db;Database=test;UID=u", "DataSource=db;Database=test;User=u")]
    [InlineData(DbServerType.Oracle, "Server=db;Port=1521;Database=test;UserId=u", "Data Source=//db:1521/test;Port=1521;UserId=u", "Data Source=//db:1521/test;User Id=u")]
    public void MixedAndStandardInputsReachNativeBuilder(DbServerType Type, string Standard, string Mixed, string Native)
    {
        DbConAdapter Adapter = DbConAdapters.Get(Type);
        SqlProvider Provider = SqlProviders.GetSqlProvider(Type);
        var Expected = Provider.CreateConnectionStringBuilder(Native);
        foreach (string Input in new[] { Standard, Mixed, Native })
        {
            string Output = Adapter.ToNativeConnectionString(Input);
            Assert.True(Expected.EquivalentTo(Provider.CreateConnectionStringBuilder(Output)));
            Assert.Equal(Output, Adapter.ToNativeConnectionString(Output));
        }
    }

    /// <summary>
    /// Rejects inconsistent or unverifiable values regardless of their order.
    /// </summary>
    [Theory]
    [InlineData(DbServerType.Sqlite, "Password=secret", "Password=Secret")]
    [InlineData(DbServerType.Sqlite, "ApplicationName=secret", "applicationname=Secret")]
    [InlineData(DbServerType.Sqlite, "Password=' secret '", "Pwd=secret")]
    [InlineData(DbServerType.PostgreSql, "Host=db", "Server=db2")]
    [InlineData(DbServerType.MsSql, "Data Source=db,1433", "Port=1434")]
    [InlineData(DbServerType.Oracle, "Data Source=//db:1521/test", "Port=1522")]
    [InlineData(DbServerType.Oracle, "Data Source=SALES_ALIAS", "Port=1521")]
    [InlineData(DbServerType.Oracle, "Data Source=(DESCRIPTION=(ADDRESS=(HOST=db)))", "Server=db")]
    [InlineData(DbServerType.Oracle, "Data Source=SALES_ALIAS", "Database=SALES_ALIAS")]
    public void ConflictsAreOrderIndependent(DbServerType Type, string Left, string Right)
    {
        DbConAdapter Adapter = DbConAdapters.Get(Type);
        foreach (string Input in new[] { Left + ";" + Right, Right + ";" + Left })
        {
            var Error = Assert.Throws<FormatException>(() => Adapter.ToNativeConnectionString(Input));
            Assert.DoesNotContain("secret", Error.ToString(), StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// Repetitions compare decoded values and retain additional keyword spelling.
    /// </summary>
    [Fact]
    public void OrderedOptionsPreserveQuotedValues()
    {
        DbConAdapter Adapter = DbConAdapters.Get(DbServerType.PostgreSql);
        string Input = """Host=db;Server="db";ApplicationName=One;applicationname='One';Password=" α"";=β ";Extra=;OtherKey='it''s'""";
        string Native = Adapter.ToNativeConnectionString(Input);
        Assert.Contains("ApplicationName=One", Native);
        var Props = Adapter.Parse(Native);
        Assert.Equal(5, Props.Count);
        Assert.Equal(" α\";=β ", Props.GetValue(DbConPropType.Password));
        Assert.Equal("", Props.Single(Item => Item.Keyword == "Extra").Value);
        Assert.Equal("it's", Props.Single(Item => Item.Keyword == "OtherKey").Value);
        Assert.DoesNotContain("secret", Assert.Throws<FormatException>(() => Adapter.Parse("Password='secret")).ToString());
    }

    /// <summary>
    /// Preserves aliases, descriptors and IPv6 addresses with independent options.
    /// </summary>
    [Theory]
    [InlineData("SALES_ALIAS")]
    [InlineData("(DESCRIPTION=(ADDRESS=(HOST=db)))")]
    [InlineData("//[::1]:1521/sales")]
    public void OracleSourceRoundTrips(string Source)
    {
        DbConAdapter Adapter = DbConAdapters.Get(DbServerType.Oracle);
        string Output = Adapter.ToNativeConnectionString("Data Source=" + Source + ";UserId=teo");
        var Builder = new System.Data.Common.DbConnectionStringBuilder { ConnectionString = Output };
        Assert.Equal(Source, Builder["Data Source"]);
        Assert.Equal("teo", Builder["User Id"]);
    }

    /// <summary>
    /// Ensures a cached conversion is private to the text and provider and excluded from JSON.
    /// </summary>
    [Fact]
    public void NativeCacheFollowsExactInputs()
    {
        DbConnectionInfo Info = new() { ConnectionString = "Database=[Data]/a.db;Password=abc" };
        string First = Info.NativeConnectionString;
        Info.ConnectionString = new string(Info.ConnectionString.ToCharArray());
        Info.DbServerType = DbServerType.Sqlite;
        Assert.Same(First, Info.NativeConnectionString);
        Assert.Contains("[Data]", First);
        Assert.DoesNotContain("NativeConnectionString", Json.Serialize(Info));
        Info.ConnectionString = "Database=[Data]/a.db;Password=Abc";
        Assert.Contains("Abc", Info.NativeConnectionString);
        Info.DbServerType = DbServerType.PostgreSql;
        Assert.StartsWith("Database=", Info.NativeConnectionString);
        Parallel.For(0, 500, Index =>
        {
            Info.ConnectionString = "Database=db" + Index;
            Assert.StartsWith("Database=db", Info.NativeConnectionString);
        });
        Assert.Equal(Info.ConnectionString, Info.NativeConnectionString);
    }

    /// <summary>
    /// JSON remains editable after failed conversion. Exercises a real SQLite connection and transaction.
    /// </summary>
    [Fact]
    public void BadSettingsCanBeCorrectedAfterLoading()
    {
        DbConnectionInfo Info = Json.Deserialize<DbConnectionInfo>("""{"ConnectionString":"Database=a;Database=b","DbServerType":"Sqlite"}""");
        SqlProvider Provider = Info.GetSqlProvider();
        Assert.False(Provider.CanConnect(Info));
        Assert.Throws<FormatException>(() => Provider.CanConnect(Info, true));
        Info.ConnectionString = "Database=:memory:;Foreign Keys=True";
        using (var Connection = Provider.OpenConnection(Info))
        {
            Assert.Equal(ConnectionState.Open, Connection.State);
        }
        using (var Context = Provider.BeginTransactionContext(Info))
        {
            Context.Rollback();
        }
    }

    /// <summary>
    /// Deliberately claims one keyword for two different properties.
    /// </summary>
    private sealed class ConflictingAdapter : DbConAdapter
    {
        /// <summary>
        /// Creates overlapping aliases differing only in case.
        /// </summary>
        public ConflictingAdapter() : base([
            new DbConPropDef { PropType = DbConPropType.Server, NativeKey = "Host" },
            new DbConPropDef { PropType = DbConPropType.Database, Aliases = ["HOST"] }
        ])
        {
        }

        /// <summary>
        /// Gets the server type for this test.
        /// </summary>
        public override DbServerType ServerType
        {
            get
            {
                return DbServerType.PostgreSql;
            }
        }
    }

    /// <summary>
    /// Checks definition ownership and isolation from edits to returned arrays.
    /// </summary>
    [Fact]
    public void KeywordOwnershipIsStable()
    {
        var Error = Assert.Throws<InvalidOperationException>(() => new ConflictingAdapter());
        Assert.Contains("ConflictingAdapter", Error.Message);
        Assert.Contains("Server", Error.Message);
        Assert.Contains("Database", Error.Message);
        Assert.Contains("HOST", Error.Message);
        DbConAdapter Adapter = new SqliteConAdapter();
        var Definition = Adapter.PropDefs.First(Item => Item.PropType == DbConPropType.Database);
        Definition.NativeKey = "Changed";
        Definition.Aliases[0] = "Changed";
        Assert.Equal("Data Source=a", Adapter.ToNativeConnectionString("DataSource=a"));
        Assert.Equal(DbConPropType.Other, Assert.Single(Adapter.Parse("TrustServerCertificate=True")).PropType);
    }

    /// <summary>
    /// Uses the standard Database spelling for SQLite creation and runtime checks.
    /// </summary>
    [Fact]
    public void StandardSettingsSupportSqliteFileOperations()
    {
        string FileName = Path.Combine(Path.GetTempPath(), $"δοκιμή;{Guid.NewGuid():N}.db");
        DbConnectionInfo Info = new() { ConnectionString = $"Database=\"{FileName}\";Pooling=False" };
        SqlProvider Provider = Info.GetSqlProvider();
        try
        {
            Assert.False(Provider.DatabaseExists(Info));
            Assert.True(Provider.CreateDatabase(Info));
            Assert.True(Provider.DatabaseExists(Info));
            Assert.True(Provider.CanConnect(Info, true));
            Assert.NotEmpty(Provider.GetServerVersion(Info));
        }
        finally
        {
            File.Delete(FileName);
        }
    }
}
