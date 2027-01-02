namespace Tripous.Tests;

/// <summary>
/// Verifies parameter binding through both local and remote locator execution.
/// </summary>
[Collection("Database registry")]
public class LocatorParameterTests
{
    /// <summary>
    /// Resolves the edited row's parent even if another parent is current and rejects stale replies.
    /// </summary>
    [Fact]
    public void CapturesImmediateMaster()
    {
        LocatorDef Definition = new() { Name = "ByPartner" };
        LocatorParameterDef Parameter = Definition.AddParameter("PartnerId", DataFieldType.String, "PersonId");
        Parameter.SourceScope = LocatorSourceScope.Master;
        Definition.AddParameter("Item", DataFieldType.String, "ItemId");
        string Packet = Json.Serialize(new JsonLocatorDef(Definition));
        Assert.Contains("\"Master\"", Packet);
        JsonLocatorDef Parsed = Json.Deserialize<JsonLocatorDef>(Packet);
        Assert.Equal(LocatorSourceScope.Master, Parsed.Parameters[0].SourceScope);
        Assert.Equal(LocatorSourceScope.Row, Parsed.Parameters[1].SourceScope);
        Assert.Equal(LocatorSourceScope.Master, ((LocatorDef)Definition.Clone()).Parameters[0].SourceScope);

        using (MemTable tblMaster = new("Header"))
        {
            using (MemTable tblDetail = new("Line") { DetailField = "HeaderId" })
            {
                tblMaster.Columns.Add("Id", typeof(string));
                tblMaster.Columns.Add("PersonId", typeof(string));
                tblDetail.Columns.Add("Id", typeof(string));
                tblDetail.Columns.Add("HeaderId", typeof(string));
                tblDetail.Columns.Add("ItemId", typeof(string));
                tblMaster.AddDetail(tblDetail);
                tblMaster.Rows.Add("A", "first");
                DataRow Parent = tblMaster.Rows.Add("B", "second");
                DataRow Line = tblDetail.Rows.Add("1", "B", "product");
                LocatorContext Context = LocatorContext.FromRow(Definition, Line);
                Assert.Same(Parent, Context.MasterRow);
                Assert.Equal("second", Context.Parameters["PartnerId"]);
                Assert.Equal("product", Context.Parameters["Item"]);
                Assert.True(Context.Matches(Definition, Line));
                Parent["PersonId"] = "changed";
                Assert.False(Context.Matches(Definition, Line));
                tblMaster.Rows.Add("C", "second");
                Line["HeaderId"] = "C";
                Assert.False(Context.Matches(Definition, Line));
                Line["HeaderId"] = "missing";
                Assert.Null(LocatorContext.FromRow(Definition, Line).Parameters["PartnerId"]);
            }
        }
        Parameter.SourceScope = (LocatorSourceScope)99;
        Assert.Throws<InvalidOperationException>(Parameter.CheckDescriptor);
    }

    /// <summary>
    /// Rejects names owned by the runtime even when their case differs.
    /// </summary>
    [Theory]
    [InlineData("Row")]
    [InlineData("dataRow")]
    [InlineData("connectionName")]
    [InlineData("TRIPOUSLOCATORVALUE")]
    public void ReservedNamesAreRejected(string Name)
    {
        LocatorDef Definition = new();
        LocatorParameterDef Parameter = Definition.AddParameter(Name, DataFieldType.String, "CustomerId");
        Assert.Throws<InvalidOperationException>(Parameter.CheckDescriptor);
    }

    /// <summary>
    /// Checks the date-only representation and the separate local execution value.
    /// </summary>
    [Fact]
    public void CapturesTypedInputs()
    {
        LocatorDef Definition = new() { Name = "ByDate" };
        Definition.AddParameter("Day", DataFieldType.Date, "CreatedAt");
        Definition.AddParameter("Active", DataFieldType.Boolean, "IsActive");
        using (DataTable tblRows = new())
        {
            tblRows.Columns.Add("CreatedAt", typeof(DateTime));
            tblRows.Columns.Add("IsActive", typeof(bool));
            DateTime Date = new(2026, 12, 27, 12, 30, 0);
            DataRow Row = tblRows.Rows.Add(Date, true);
            LocatorContext Context = LocatorContext.FromRow(Definition, Row);
            Assert.Equal(Date.Date, Context.Params["Day"]);
            Assert.Equal(1, Context.Parameters["Active"]);
            Assert.True(Context.Matches(Definition, Row));
            Assert.Contains("2026-12-27", Json.Serialize(Context.Parameters));
            Assert.Equal(DateOnly.FromDateTime(Date), Context.Parameters["Day"]);
            Row["IsActive"] = false;
            Assert.False(Context.Matches(Definition, Row));
        }
    }

    /// <summary>
    /// Exercises browse, search, key reload, missing input and malformed remote requests.
    /// </summary>
    [Fact]
    public void RestrictsContactsToCurrentCustomer()
    {
        RemOp.Initialize();
        string Name = $"Contacts{Guid.NewGuid():N}";
        string FilePath = Path.Combine(Path.GetTempPath(), $"{Name}.db");
        DbConnectionInfo Info = new() { Name = Name, ConnectionString = $"Data Source={FilePath};Pooling=False" };
        ModuleDef Module = new() { Name = Name, ConnectionName = Name };
        Module.Table.Name = "Activity";
        Module.Table.AddInteger("CustomerId");
        Module.Table.AddString("ContactId", 40).Locator = Name;
        Db.Connections.Add(Info);
        DataRegistry.Modules.Add(Module);
        LocatorDef Definition = DataRegistry.AddLocator(Name);
        try
        {
            SqlStore Store = new(Info);
            Store.ExecSql(@"
                create table Contact (Id text primary key, CustomerId integer, Name text);
                insert into Contact values ('A', 1, 'Same'), ('B', 2, 'Same')");
            Definition.Source = "select Id, Name from Contact where CustomerId = :Owner";
            Definition.Add("Id");
            Definition.Add("Name");
            Definition.AddParameter("Owner", DataFieldType.Integer, "CustomerId");
            Definition.AddSearchFields("Name");
            Definition.AddResultFields("Id", "Name");

            JsonLocatorDef Packet = Json.Deserialize<JsonLocatorDef>(Json.Serialize(new JsonLocatorDef(Definition)));
            JsonLocatorParameter Parameter = Assert.Single(Packet.Parameters);
            Assert.Equal("Owner", Parameter.Name);
            Assert.Equal(DataFieldType.Integer, Parameter.DataType);
            Assert.Equal("CustomerId", Parameter.SourceField);
            Assert.Equal("CustomerId", Assert.Single(((LocatorDef)Definition.Clone()).Parameters).SourceField);

            using (DataTable tblWork = new())
            {
                tblWork.Columns.Add("CustomerId", typeof(long));
                DataRow Row = tblWork.Rows.Add(1L);
                LocatorRequest Search = new() { Context = LocatorContext.FromRow(Definition, Row) };
                Search.Context.Params["ConnectionName"] = Name;
                Assert.Same(Row, Search.Context.Params["Row"]);
                Assert.Equal(1, Assert.Single(Search.Context.Parameters).Value);
                LocatorResult Local = Locators.Execute(Definition, Search);
                using (MemTable tblLocal = Local.Table)
                {
                    Assert.True(Local.HasSingleResult);
                    Assert.Equal("A", tblLocal.Rows[0]["Id"]);
                }

                UserContext User = new(new AppUser { UserLevel = UserLevel.Admin });
                RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "Locator.Execute" };
                Request["ModuleName"] = Name;
                Request["ReferenceField"] = "ContactId";
                LocatorExecute.SetSearchParams(Request, Search);
                string JsonText = Json.Serialize(Request);
                Assert.DoesNotContain("ConnectionName", JsonText);
                Assert.DoesNotContain("DataRow", JsonText);
                Assert.Equal("SingleResult", RemoteOperations.Execute(Request, User)["Status"]);
                Search.SearchTerm = "Sam";
                Search.IsMultiRow = true;
                LocatorExecute.SetSearchParams(Request, Search);
                RemoteResponse Response = RemoteOperations.Execute(Json.Deserialize<RemoteRequest>(Json.Serialize(Request)), User);
                Assert.True(Response.IsSuccess, Response.ErrorText);
                Assert.Equal("A", Assert.Single(Assert.IsType<JsonDataTable>(Response["Table"]).Rows).Data[0]);

                Search.KeyValue = "B";
                LocatorExecute.SetSearchParams(Request, Search);
                LocatorResult WrongCustomer = Locators.Execute(Definition, Search);
                using (MemTable tblWrongCustomer = WrongCustomer.Table)
                {
                    Assert.Equal(LocatorResultStatus.NoResult, WrongCustomer.Status);
                }
                Assert.Equal("NoResult", RemoteOperations.Execute(Request, User)["Status"]);
                Row["CustomerId"] = 2L;
                Assert.False(Search.Context.Matches(Definition, Row));
                Search.Context = LocatorContext.FromRow(Definition, Row);
                LocatorExecute.SetSearchParams(Request, Search);
                Assert.Equal("SingleResult", RemoteOperations.Execute(Request, User)["Status"]);

                Row["CustomerId"] = DBNull.Value;
                Search.Context = LocatorContext.FromRow(Definition, Row);
                Assert.Equal(LocatorResultStatus.NoResult, Locators.Execute(Definition, Search).Status);
                LocatorExecute.SetSearchParams(Request, Search);
                Assert.Equal("NoResult", RemoteOperations.Execute(Request, User)["Status"]);
                Request.Params.Remove("Parameters");
                Assert.Equal("NoResult", RemoteOperations.Execute(Request, User)["Status"]);
                foreach (object Invalid in new object[]
                {
                    new { Row = 1 }, new { ConnectionName = Name }, new { TripousLocatorValue = 1 },
                    new { Other = 1 }, new { Owner = true }, new { Owner = 1.5 }, new { Owner = 2147483648L },
                    new { Owner = new[] { 1 } }, new { Owner = new { Id = 1 } }, new Dictionary<string, object> { ["Owner"] = 1, ["owner"] = 2 }, "wrong"
                })
                {
                    Request["Parameters"] = Invalid;
                    Assert.False(RemoteOperations.Execute(Json.Deserialize<RemoteRequest>(Json.Serialize(Request)), User).IsSuccess);
                }
            }
        }
        finally
        {
            DataRegistry.Locators.Remove(Definition);
            DataRegistry.Modules.Remove(Module);
            Db.Connections.Remove(Name);
            File.Delete(FilePath);
        }
    }
}
