/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

using FirebirdSql.Data.FirebirdClient;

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
        string Standard = Adapter.ToConnectionString(Adapter.Parse(Text));
        Assert.True(After.EquivalentTo(Provider.CreateConnectionStringBuilder(Adapter.ToNativeConnectionString(Standard))));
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
            string StandardText = Adapter.ToConnectionString(Adapter.Parse(Input));
            string Restored = Adapter.Construct(Adapter.Parse(StandardText));
            Assert.True(Provider.CreateConnectionStringBuilder(Output).EquivalentTo(Provider.CreateConnectionStringBuilder(Restored)));
            Assert.Equal(StandardText, Adapter.ToConnectionString(Adapter.Parse(StandardText)));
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

    /// <summary>
    /// Compares the shared Java examples with native C# settings for each provider.
    /// </summary>
    [Theory]
    [InlineData(DbServerType.Sqlite, "Database=Catalog;Password=\"a;b=c\";")]
    [InlineData(DbServerType.MsSql, "Server=db;Database=Catalog;UserId=tester;Password=\"a;b=c\";")]
    [InlineData(DbServerType.PostgreSql, "Server=db;Database=Catalog;UserId=tester;Password=\"a;b=c\";")]
    [InlineData(DbServerType.Oracle, "Server=db;Database=Catalog;UserId=tester;Password=\"a;b=c\";")]
    [InlineData(DbServerType.Firebird, "Server=db;Database=Catalog;UserId=tester;Password=\"a;b=c\";Charset=UTF8;")]
    [InlineData(DbServerType.MySql, "Server=db;Database=Catalog;UserId=tester;Password=\"a;b=c\";Charset=utf8mb4;")]
    public void CreatesTripousConnections(DbServerType Type, string Expected)
    {
        SqlProvider Provider = SqlProviders.GetSqlProvider(Type);
        DbConAdapter Adapter = Provider.ConnectionStringAdapter;
        string Text = Adapter.CreateConnectionString("db", "Catalog", "tester", "a;b=c");
        Assert.Equal(Expected, Text);
        string Native = Provider.CreateConnectionString("db", "Catalog", "tester", "a;b=c");
        var Original = Provider.CreateConnectionStringBuilder(Native);
        var Restored = Provider.CreateConnectionStringBuilder(Adapter.ToNativeConnectionString(Text));
        if (Original is FbConnectionStringBuilder Firebird)
        {
            // Firebird keeps aliases such as "initial catalog" and "database" as different keys.
            var Actual = Assert.IsType<FbConnectionStringBuilder>(Restored);
            Assert.Equal(Firebird.DataSource, Actual.DataSource);
            Assert.Equal(Firebird.Port, Actual.Port);
            Assert.Equal(Firebird.Database, Actual.Database);
            Assert.Equal(Firebird.UserID, Actual.UserID);
            Assert.Equal(Firebird.Password, Actual.Password);
            Assert.Equal(Firebird.Charset, Actual.Charset);
        }
        else
        {
            Assert.True(Original.EquivalentTo(Restored));
        }
        Assert.Equal("Database=Catalog;", Adapter.ToConnectionString(Adapter.Parse("Database=Catalog")));
    }

    /// <summary>
    /// Verifies SQLite path validation, quoting and the distinction between absent and empty credentials.
    /// </summary>
    [Fact]
    public void CreatesTripousSqliteConnections()
    {
        DbConAdapter Adapter = DbConAdapters.Get(DbServerType.Sqlite);
        string Path = " Δεδομένα;\"α\".db ";
        string Text = Adapter.CreateConnectionString(null, Path, null, "");
        Assert.Equal("Database=\" Δεδομένα;\"\"α\"\".db \";Password=;", Text);
        Assert.Equal(Path, Adapter.Parse(Text).GetValue(DbConPropType.Database));
        Assert.Equal("", Adapter.Parse(Text).GetValue(DbConPropType.Password));
        Assert.Equal("Database=:memory:;", Adapter.CreateConnectionString(null, ":memory:", null, null));
        Assert.Throws<ArgumentException>(() => Adapter.CreateConnectionString(null, " ", null, null));
    }

    /// <summary>
    /// Exercises edited values, escaped keywords and ordered output without mutating the caller's list.
    /// </summary>
    [Fact]
    public void TripousOutputPreservesEditsAndOrder()
    {
        DbConAdapter Adapter = DbConAdapters.Get(DbServerType.PostgreSql);
        var Props = Adapter.Parse("Host=db;UID=test;Pwd=old;A==B=;extra=One");
        string Password = "\u00a0'π\";=x\nServer=other\u0085";
        Props.SetValue(DbConPropType.Password, Password);
        Props.Add(new DbConProp { PropType = DbConPropType.Other, Keyword = "EXTRA", Value = "One" });
        Props.Add(new DbConProp { PropType = DbConPropType.Port, Value = null });
        Props.Add(new DbConProp { PropType = DbConPropType.Other, Keyword = "Username", Value = "test" });
        string Before = Json.Serialize(Props);
        string Text = Adapter.ToConnectionString(Props);
        Assert.Equal(Before, Json.Serialize(Props));
        Assert.StartsWith("Server=db;UserId=test;Password=\"", Text);
        Assert.EndsWith(";A==B=;extra=One;", Text);
        var Restored = Adapter.Parse(Text);
        Assert.Equal(Password, Restored.GetValue(DbConPropType.Password));
        Assert.Equal("", Restored.Single(Item => Item.Keyword == "A=B").Value);
        Assert.Equal(Text, Adapter.ToConnectionString(Restored));
    }

    /// <summary>
    /// Rejects conflicting logical and additional options without reporting values.
    /// </summary>
    [Theory]
    [InlineData(DbConPropType.Password, "Pwd")]
    [InlineData(DbConPropType.Other, "Extra")]
    public void TripousOutputRejectsConflicts(DbConPropType Type, string Key)
    {
        DbConAdapter Adapter = DbConAdapters.Get(DbServerType.PostgreSql);
        List<DbConProp> Props = [
            new DbConProp { PropType = Type, Keyword = Key, Value = "secret1" },
            new DbConProp { PropType = DbConPropType.Other, Keyword = Key.ToUpperInvariant(), Value = "secret2" }
        ];
        var Error = Assert.Throws<FormatException>(() => Adapter.ToConnectionString(Props));
        Assert.DoesNotContain("secret", Error.ToString());
    }

    /// <summary>
    /// Rejects malformed additional keys and embedded null characters.
    /// </summary>
    [Fact]
    public void TripousOutputRejectsMalformedOptions()
    {
        DbConAdapter Adapter = DbConAdapters.Get(DbServerType.PostgreSql);
        foreach (string Key in new string[] { null, "", " leading", "trailing ", "A;B", "A\tB" })
        {
            DbConProp Option = new() { PropType = DbConPropType.Other, Keyword = Key, Value = "secret" };
            var Error = Assert.Throws<FormatException>(() => Adapter.ToConnectionString([Option]));
            Assert.DoesNotContain("secret", Error.ToString());
        }
        Assert.Throws<FormatException>(() => Adapter.CreateConnectionString("db", "test", "u", "a\0b"));
    }

    /// <summary>
    /// Keeps the SQL Server protocol and checks a separately supplied port.
    /// </summary>
    [Fact]
    public void TripousOutputPreservesSqlServerProtocol()
    {
        DbConAdapter Adapter = DbConAdapters.Get(DbServerType.MsSql);
        string Text = Adapter.CreateConnectionString("tcp:db,1433", "test", null, null);
        var Props = Adapter.Parse(Text);
        Assert.Equal("tcp:db", Props.GetValue(DbConPropType.Server));
        Assert.Equal("1433", Props.GetValue(DbConPropType.Port));
        Assert.Equal("Data Source=tcp:db,1433;Initial Catalog=test", Adapter.Construct(Props));
        Props.Get(DbConPropType.Server).Value = "tcp:db,1434";
        Assert.Throws<FormatException>(() => Adapter.ToConnectionString(Props));
    }

    /// <summary>
    /// Preserves the difference between Easy Connect endpoints and opaque Oracle sources.
    /// </summary>
    [Fact]
    public void TripousOutputPreservesOracleSources()
    {
        DbConAdapter Adapter = DbConAdapters.Get(DbServerType.Oracle);
        string Expected = "Server=db;Port=1521;Database=test;";
        Assert.Equal(Expected, Adapter.CreateConnectionString("db:1521", "test", null, null));
        Assert.Equal(Expected, Adapter.CreateConnectionString("//db:1521/test", null, null, null));
        foreach (string Source in new[] { "SALES_ALIAS", "(DESCRIPTION=(ADDRESS=(HOST=db)))" })
        {
            string Text = Adapter.CreateConnectionString(Source, null, "u", null);
            Assert.StartsWith("Data Source=", Text);
            Assert.Equal(Text, Adapter.ToConnectionString(Adapter.Parse(Text)));
            Assert.Equal(Source, Adapter.Parse(Text).GetValue(DbConPropType.Database));
            Assert.Throws<FormatException>(() => Adapter.ToNativeConnectionString(Text + "Port=1521"));
        }
    }
}
