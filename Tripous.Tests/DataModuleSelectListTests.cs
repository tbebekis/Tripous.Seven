/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Tests;

/// <summary>
/// Tests remote selection of data module lists.
/// </summary>
[Collection("Database registry")]
public class DataModuleSelectListTests
{
    /// <summary>
    /// Supplies custom SQL and a bound parameter for one registered SELECT.
    /// </summary>
    public class ListSqlModule : DataModule
    {
        /// <summary>
        /// Restricts the custom SELECT to the names after Alice.
        /// </summary>
        protected override string BuildListSelectSql(SelectDef Select, JsonSelectFilters Filters, out SqlParams Params)
        {
            if (Select.Name != "Custom")
                return base.BuildListSelectSql(Select, Filters, out Params);
            Params = new SqlParams().Add("AfterName", "Alice");
            return $"select * from ({Select.SqlText}) X where X.Name > {SqlProvider.GlobalPrefix}AfterName order by X.Name";
        }
        /// <summary>
        /// Accepts a named value for the application's active filter.
        /// </summary>
        protected override int ConvertSelectFilterBoolean(object Value)
            => Equals(Value, "yes") ? 1 : base.ConvertSelectFilterBoolean(Value);
    }

    // ● public
    /// <summary>
    /// Selects registered statements with validated filters and the row limit.
    /// </summary>
    [Fact]
    public void SelectListUsesRegisteredSelectsAndFilters()
    {
        string ConnectionName = $"Connection_{Guid.NewGuid():N}";
        string ModuleName = $"Module_{Guid.NewGuid():N}";
        string FilePath = Path.Combine(Path.GetTempPath(), $"tripous-remote-list-{Guid.NewGuid():N}.db");
        int OriginalLimit = Db.Settings.DefaultRowLimit;
        ModuleDef Definition = new() { Name = ModuleName, ConnectionName = ConnectionName, ClassName = typeof(ListSqlModule).AssemblyQualifiedName };
        Definition.Table.Name = "Customer";
        Definition.Table.Fields.Add(new FieldDef { Name = "Id" });
        Definition.Table.Fields.Add(new FieldDef { Name = "Name" });
        Definition.SelectList.Add("First", "SELECT Id, Name, IsActive, Amount FROM Customer ORDER BY Name");
        Definition.SelectList.Add("Second", "SELECT Id, Name FROM Customer ORDER BY Name DESC");
        Definition.SelectList.Add("Terminated", "SELECT Id, Name FROM Customer ORDER BY Name; -- trailing comment");
        Definition.SelectList.Add("Custom", "SELECT Id, Name FROM Customer");
        Definition.SelectList.Add("Limited", "SELECT Id, Name FROM Customer LIMIT 1");
        Definition.SelectList.Get("First").FilterDefs.Add("Name");
        Definition.SelectList.Get("First").AddFilter("IsActive", FilterDataType: DataFieldType.Boolean);
        Definition.SelectList.Get("First").AddFilter("Amount", FilterDataType: DataFieldType.Integer);
        Definition.SelectList.Get("Second").AddFilter("Name", ConditionOp: ConditionOp.Between);
        Definition.SelectList.Get("Terminated").FilterDefs.Add("Name");
        Definition.SelectList.Get("Limited").FilterDefs.Add("Name");
        try
        {
            Db.Connections.Add(new DbConnectionInfo { Name = ConnectionName, ConnectionString = $"Data Source={FilePath};Pooling=False" });
            DataRegistry.Modules.Add(Definition);
            SqlStore Store = SqlStores.CreateSqlStore(ConnectionName);
            Store.ExecSql("CREATE TABLE Customer (Id TEXT PRIMARY KEY, Name TEXT, IsActive INTEGER, Amount INTEGER)");
            Store.ExecSql("INSERT INTO Customer VALUES ('C1', 'Alice', 0, 5), ('C2', 'Zoe', 1, 15), ('C3', 'Bob', 0, 5)");
            Db.Settings.DefaultRowLimit = 1;
            DataModule Module = Definition.Create();
            SelectDef Select = Module.ModuleDef.SelectList.Get("Terminated");
            SqlFilterDefs Filters = new();
            Filters.Add("Name", ConditionOp: ConditionOp.Contains).Value = "oe";
            Assert.Equal(1, Module.ListSelect(Select, Filters));
            Assert.Equal("Zoe", Module.ListTable.Rows[0]["Name"]);
            Filters[0].Value = "O'Reilly";
            Assert.Equal(0, Module.ListSelect(Select, Filters));
            Assert.Equal(1, Module.ListSelect(Select, new SqlFilterDefs()));
            Assert.Equal("Alice", Module.ListTable.Rows[0]["Name"]);

            SelectDef Ordered = new()
            {
                Name = "Ordered",
                SqlText = @"SELECT C.Id, C.Name AS Customer, C.IsActive,
                                   ROW_NUMBER() OVER (ORDER BY C.Name) AS PositionNumber
                            FROM (SELECT * FROM Customer ORDER BY Id DESC) C
                            WHERE 'order by' = 'order by'
                            ORDER -- ignore ORDER BY Id
                            BY C.Name DESC, C.Id; -- end"
            };
            SqlFilterDefs Inactive = new();
            Inactive.Add("IsActive", FilterDataType: DataFieldType.Integer).Value = 0;
            Assert.Equal(1, Module.ListSelect(Ordered, Inactive));
            Assert.Equal("Bob", Module.ListTable.Rows[0]["Customer"]);
            Assert.Equal(2L, Module.ListTable.Rows[0]["PositionNumber"]);

            Ordered.SqlText = @"SELECT Id, IsActive FROM Customer ORDER BY Name DESC";
            Ordered.AddFilter("IsActive", FilterDataType: DataFieldType.Integer);
            SelectViewDef View = new() { Name = "OrderedView", ConnectionName = ConnectionName, Select = Ordered };
            Dictionary<string, string> Values = new() { ["IsActive"] = "0" };
            using (DataTable tblRows = View.Create().Execute(Values))
            {
                Assert.Equal("C3", tblRows.Rows[0]["Id"]);
                Assert.False(tblRows.Columns.Contains("Name"));
            }

            Ordered.SqlText = @"SELECT Id, Name, IsActive FROM Customer
                                ORDER BY Name DESC LIMIT 1";
            using (DataTable tblRows = View.Create().Execute(Values))
            {
                Assert.Empty(tblRows.Rows.Cast<DataRow>());
            }

            RemOp.Initialize();
            RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "DataModule.SelectList" };
            Request.Params["ModuleName"] = ModuleName;
            Request.Params["Filters"] = Array.Empty<object>();
            Request = Json.Deserialize<RemoteRequest>(Json.Serialize(Request));
            RemoteResponse First = RemoteOperations.Execute(Request);
            Assert.True(First.IsSuccess, First.ErrorText);
            Assert.Equal("Success", First["TableSetResultStatus"]);
            Assert.Equal("First", First["SelectName"]);
            Assert.Equal("Alice", Assert.Single(Assert.IsType<JsonDataTable>(First["Table"]).Rows).Data[1]);
            Request.Params["SelectName"] = "second";
            RemoteResponse Second = RemoteOperations.Execute(Request);
            Assert.True(Second.IsSuccess, Second.ErrorText);
            Assert.Equal("Second", Second["SelectName"]);
            Assert.Equal("Zoe", Assert.Single(Assert.IsType<JsonDataTable>(Second["Table"]).Rows).Data[1]);
            Request.Params["SelectName"] = "Custom";
            RemoteResponse Custom = RemoteOperations.Execute(Request);
            Assert.True(Custom.IsSuccess, Custom.ErrorText);
            Assert.Equal("Custom", Custom["SelectName"]);
            Assert.Equal("Bob", Assert.Single(Assert.IsType<JsonDataTable>(Custom["Table"]).Rows).Data[1]);
            Request.Params["SelectName"] = "missing";
            Assert.False(RemoteOperations.Execute(Request).IsSuccess);
            Request.Params["SelectName"] = "First";
            Request.Params["Filters"] = new[] { new JsonSelectFilter { Name = "Name", ConditionOp = "Contains", Value = "oe" } };
            RemoteResponse Filtered = RemoteOperations.Execute(Request);
            Assert.True(Filtered.IsSuccess, Filtered.ErrorText);
            Assert.Equal("Zoe", Assert.Single(Assert.IsType<JsonDataTable>(Filtered["Table"]).Rows).Data[1]);
            Request = Json.Deserialize<RemoteRequest>(Json.Serialize(Request));
            Filtered = RemoteOperations.Execute(Request);
            Assert.True(Filtered.IsSuccess, Filtered.ErrorText);
            Assert.Equal("Zoe", Assert.Single(Assert.IsType<JsonDataTable>(Filtered["Table"]).Rows).Data[1]);
            Request.Params["Filters"] = new[]
            {
                new JsonSelectFilter { Name = "IsActive", Value = true },
                new JsonSelectFilter { Name = "Amount", ConditionOp = "Between", Value = 10, Value2 = 20 },
            };
            Request = Json.Deserialize<RemoteRequest>(Json.Serialize(Request));
            Filtered = RemoteOperations.Execute(Request);
            Assert.True(Filtered.IsSuccess, Filtered.ErrorText);
            Assert.Equal("Zoe", Assert.Single(Assert.IsType<JsonDataTable>(Filtered["Table"]).Rows).Data[1]);
            Request.Params["Filters"] = new[] { new JsonSelectFilter { Name = "IsActive", Value = "yes" } };
            Request = Json.Deserialize<RemoteRequest>(Json.Serialize(Request));
            Filtered = RemoteOperations.Execute(Request);
            Assert.True(Filtered.IsSuccess, Filtered.ErrorText);
            Assert.Equal("Zoe", Assert.Single(Assert.IsType<JsonDataTable>(Filtered["Table"]).Rows).Data[1]);
            Request.Params["Filters"] = new[] { new JsonSelectFilter { Name = "Name", ConditionOp = "Contains", Value = "oe" } };
            Request.Params["SelectName"] = "Terminated";
            Filtered = RemoteOperations.Execute(Request);
            Assert.True(Filtered.IsSuccess, Filtered.ErrorText);
            Assert.Equal("Zoe", Assert.Single(Assert.IsType<JsonDataTable>(Filtered["Table"]).Rows).Data[1]);
            Request.Params["SelectName"] = "Limited";
            RemoteResponse Limited = RemoteOperations.Execute(Request);
            Assert.False(Limited.IsSuccess);
            Assert.Contains("LIMIT", Limited.ErrorText);
            Request.Params["SelectName"] = "First";
            Request.Params["Filters"] = new[] { new JsonSelectFilter { Name = "Unknown", Value = "Zoe" } };
            Assert.False(RemoteOperations.Execute(Request).IsSuccess);
            Request.Params["Filters"] = new[] { new JsonSelectFilter { Name = "Name", ConditionOp = "Greater", Value = "Zoe" } };
            Assert.False(RemoteOperations.Execute(Request).IsSuccess);

            JsonSelectFilter Range = new() { Name = "Name", ConditionOp = "Between", Value = "B", Value2 = "Bob" };
            Request.Params["Filters"] = new[] { Range };
            RemoteResponse Rejected = RemoteOperations.Execute(Request);
            Assert.False(Rejected.IsSuccess);
            Assert.Contains("Between", Rejected.ErrorText);

            Request.Params["SelectName"] = "Second";
            RemoteResponse ExplicitRange = RemoteOperations.Execute(Json.Deserialize<RemoteRequest>(Json.Serialize(Request)));
            Assert.True(ExplicitRange.IsSuccess, ExplicitRange.ErrorText);
            Assert.Equal("Bob", Assert.Single(Assert.IsType<JsonDataTable>(ExplicitRange["Table"]).Rows).Data[1]);

            Range.ConditionOp = null;
            RemoteResponse DefaultRange = RemoteOperations.Execute(Json.Deserialize<RemoteRequest>(Json.Serialize(Request)));
            Assert.True(DefaultRange.IsSuccess, DefaultRange.ErrorText);
            Assert.Equal("Bob", Assert.Single(Assert.IsType<JsonDataTable>(DefaultRange["Table"]).Rows).Data[1]);
        }
        finally
        {
            Db.Settings.DefaultRowLimit = OriginalLimit;
            DataRegistry.Modules.Remove(Definition);
            Db.Connections.Remove(ConnectionName);
            if (File.Exists(FilePath))
                File.Delete(FilePath);
        }
    }

    /// <summary>
    /// Returns typed metadata on the first empty SQLite list request.
    /// </summary>
    [Fact]
    public void SelectListUsesDeclaredTypeForEmptySqliteExpression()
    {
        string Name = $"RemoteList_{Guid.NewGuid():N}";
        string FilePath = Path.Combine(Path.GetTempPath(), $"{Name}.db");
        ModuleDef Definition = new() { Name = Name, ConnectionName = Name, ClassName = typeof(ListSqlModule).AssemblyQualifiedName };
        Definition.Table.Name = "Customer";
        Definition.Table.Fields.Add(new FieldDef { Name = "Id" });
        Definition.SelectList.Add("First", @"
SELECT Id, CASE WHEN IsActive IS NOT NULL AND IsActive <> 0 THEN 'Active' ELSE 'Inactive' END AS Status, Payload
FROM Customer");
        Definition.SelectList[0].ColumnTypes["Status"] = DataColumnType.Text;
        try
        {
            Db.Connections.Add(new DbConnectionInfo { Name = Name, ConnectionString = $"Data Source={FilePath};Pooling=False" });
            DataRegistry.Modules.Add(Definition);
            SqlStore Store = SqlStores.CreateSqlStore(Name);
            Store.ExecSql("CREATE TABLE Customer (Id TEXT PRIMARY KEY, IsActive INTEGER, Payload BLOB)");

            RemOp.Initialize();
            RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "DataModule.SelectList" };
            Request.Params["ModuleName"] = Name;
            RemoteResponse Empty = RemoteOperations.Execute(Request);
            Assert.True(Empty.IsSuccess, Empty.ErrorText);
            JsonDataTable Packet = Assert.IsType<JsonDataTable>(Empty["Table"]);
            Assert.Empty(Packet.Rows);
            Assert.Equal((int)DataFieldType.String, Packet.Columns.Single(Column => Column.Name == "Status").DataType);
            Assert.Equal((int)DataFieldType.Blob, Packet.Columns.Single(Column => Column.Name == "Payload").DataType);

            Store.ExecSql("INSERT INTO Customer VALUES ('C1', 1, X'01')");
            Request.Id = Guid.NewGuid().ToString();
            RemoteResponse Populated = RemoteOperations.Execute(Request);
            Assert.True(Populated.IsSuccess, Populated.ErrorText);
            Packet = Assert.IsType<JsonDataTable>(Populated["Table"]);
            Assert.Equal("Active", Assert.Single(Packet.Rows).Data[1]);
        }
        finally
        {
            DataRegistry.Modules.Remove(Definition);
            Db.Connections.Remove(Name);
            if (File.Exists(FilePath))
            {
                File.Delete(FilePath);
            }
        }
    }

}
