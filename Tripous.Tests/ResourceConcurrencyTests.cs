/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Tests;

/// <summary>
/// Set TRIPOUS_RESOURCE_PROVIDER and TRIPOUS_RESOURCE_CONNECTION to run against a server.
/// </summary>
[Collection("System schema keys")]
public class ResourceConcurrencyTests
{
    /// <summary>
    /// Runs a competing operation between the existence check and INSERT.
    /// SQL tracing swallows callback failures, so verify completion outside the callback.
    /// </summary>
    static T Interleave<T>(Func<T> Execute, Action Compete)
    {
        bool Started = false;
        bool Completed = false;
        T Result = SqlStore.CaptureSqlStatements(Execute, Sql =>
        {
            if (!Started && Sql.TrimStart().StartsWith("insert into", StringComparison.OrdinalIgnoreCase))
            {
                Started = true;
                Compete();
                Completed = true;
            }
        });
        Assert.True(Completed);
        return Result;
    }

    /// <summary>Checks committed values, both caches, explicit saves and unrelated failures.</summary>
    [Fact]
    [Trait("Category", "Integration")]
    public async Task ConcurrentResources()
    {
        string Name = "TR" + Guid.NewGuid().ToString("N")[..10];
        string FileName = Path.Combine(Path.GetTempPath(), Name + ".db");
        string Provider = Environment.GetEnvironmentVariable("TRIPOUS_RESOURCE_PROVIDER");
        DbServerType Server = string.IsNullOrEmpty(Provider) ? DbServerType.Sqlite : Enum.Parse<DbServerType>(Provider);
        DbConnectionInfo Info = new()
        {
            Name = Name,
            DbServerType = Server,
            ConnectionString = Server == DbServerType.Sqlite ? $"Data Source={FileName};Pooling=False;Foreign Keys=True"
                : Environment.GetEnvironmentVariable("TRIPOUS_RESOURCE_CONNECTION") ?? throw new InvalidOperationException("Missing test connection.")
        };
        SqlStore Store = new(Info);
        string Languages = DbConfig.SysLangTableName;
        string Resources = DbConfig.SysStrResTableName;
        string Lang = Name + "L";
        string Table = Name + "R";
        Stack<string> Created = new();
        bool Logging = Db.Settings.LogSqlStatements;
        Action<Exception> Previous = Sys.LogExceptionProc;
        System.Collections.Concurrent.ConcurrentQueue<Exception> Errors = new();
        try
        {
            Db.Connections.Add(Info);
            DbConfig.SysLangTableName = Lang;
            DbConfig.SysStrResTableName = Table;
            Schema Schema = SystemSchema.Register(Name);
            foreach (string Target in new[] { Lang, Table })
            {
                Store.CreateTable(Schema.Versions.Single().Tables.Single(Item => Item.Name == Target).SqlText);
                Created.Push(Target);
            }
            Store.ExecSql($"insert into {Lang} (Id, Code, Name, IsDefault) values ('E', 'en', 'English', 1)");
            Store.ExecSql($"insert into {Lang} (Id, Code, Name) values ('G', 'el', 'Greek')");
            SysStrResLocalizer A = new(Store);
            SysStrResLocalizer B = new(new SqlStore(Info));
            Assert.Empty(A.GetResources("en"));
            Assert.Empty(B.GetResources("en"));
            Sys.LogExceptionProc = Errors.Enqueue;
            Db.Settings.LogSqlStatements = true;
            if (Server == DbServerType.Sqlite)
            {
                // Immediate transactions serialize writers before the SELECT.
                string[] Results = await Task.WhenAll(Task.Run(() => A.GetText("Hello", "First")),
                    Task.Run(() => B.GetText("Hello", "Second")));
                Assert.Equal(Results[0], Results[1]);
                Assert.Contains(Results[0], new[] { "First", "Second" });
                A.GetText("Save", "Fallback");
                ResourceTranslationService.Save(Store, "E", "Save", "Explicit");
            }
            else
            {
                string Winner = null;
                string Actual = Interleave(() => A.GetText("Hello", "First"),
                    () => Winner = B.GetText("Hello", "Second"));
                Assert.Equal("Second", Winner);
                Assert.Equal(Winner, Actual);
                Interleave(() =>
                {
                    ResourceTranslationService.Save(Store, "E", "Save", "Explicit");
                    return true;
                }, () => B.GetText("Save", "Fallback"));
            }
            Assert.Empty(Errors);
            Assert.Equal(1, Store.IntegerResult($"select count(*) from {Table} where ResKey = 'Hello'", 0));
            ResourceTranslationService.Save(Store, "G", "Hello", "Translated");
            SysStrResLocalizer Fresh = new(Store);
            string Stored = Fresh.GetResources("en")["Hello"];
            Assert.Equal(Stored, A.GetResources("en")["Hello"]);
            Assert.Equal(Stored, B.GetResources("en")["Hello"]);
            Assert.Equal("Explicit", Fresh.GetResources("en")["Save"]);

            Assert.Equal("Translated", Fresh.GetResources("el")["Hello"]);
            using (DataTable tblEditor = ResourceTranslationService.Load(Store))
            {
                Assert.Equal(2, tblEditor.Rows.Count);
                Assert.Equal("Translated", tblEditor.Rows.Cast<DataRow>().Single(Row => (string)Row["ResKey"] == "Hello")["Lang_2"]);
            }
            ResourceTranslationService.Save(Store, "G", "Hello", "");
            // A different unique constraint must not turn a missing translation into a success.
            Store.ExecSql($"create unique index {Name}U on {Table} (ResKey)");
            DbException Duplicate = Assert.ThrowsAny<DbException>(() => ResourceTranslationService.Save(Store, "G", "Hello", "Other"));
            Assert.True(Info.GetSqlProvider().IsUniqueConstraintViolation(Duplicate));
            Assert.Same(Duplicate, Assert.Single(Errors));
            Errors.Clear();
            ResourceTranslationService.Save(Store, "G", "GreekOnly", "Greek");
            DbException Unrelated = Assert.ThrowsAny<DbException>(() => A.GetText("E", "GreekOnly", "English"));
            Assert.Same(Unrelated, Assert.Single(Errors));
            Assert.False(A.GetResources("en").ContainsKey("GreekOnly"));
            Errors.Clear();
            DbException ForeignKey = Assert.ThrowsAny<DbException>(() => ResourceTranslationService.Save(Store, "Missing", "Fail", "Error"));
            Assert.False(Info.GetSqlProvider().IsUniqueConstraintViolation(ForeignKey));
            Assert.Same(ForeignKey, Assert.Single(Errors));
        }
        finally
        {
            Sys.LogExceptionProc = Previous;
            Db.Settings.LogSqlStatements = Logging;
            DbConfig.SysLangTableName = Languages;
            DbConfig.SysStrResTableName = Resources;
            Schema Registered = Schemas.Find("System", Name);
            if (Registered != null)
            {
                Schemas.List.Remove(Registered);
            }
            Db.Connections.Remove(Name);
            if (Server == DbServerType.Sqlite)
            {
                File.Delete(FileName);
            }
            else
            {
                foreach (string Target in Created)
                {
                    Store.ExecSql($"drop table {Target}");
                }
            }
        }
    }
}
