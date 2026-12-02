namespace MiniCrm.Lib;

/// <summary>
/// Installs sample CRM records and the initial customer number series.
/// </summary>
static public class SampleData
{
    // ● private
    /// <summary>
    /// Adds a language and a translated command title to a fresh system language catalog.
    /// </summary>
    static void LoadLanguages(SqlStore Store, System.Data.Common.DbTransaction Transaction)
    {
        string Languages = DbConfig.SysLangTableName;
        string Resources = DbConfig.SysStrResTableName;
        if (Store.Int64Result(Transaction, $"SELECT COUNT(*) FROM {Languages}", 0) > 0)
            return;

        Store.ExecSql(Transaction, $"INSERT INTO {Languages} (Id, Code, Name, CultureName, IsDefault, IsActive) VALUES ('CRM-EN', 'en', 'English', 'en-US', 1, 1)");
        Store.ExecSql(Transaction, $"INSERT INTO {Languages} (Id, Code, Name, CultureName, IsDefault, IsActive) VALUES ('CRM-EL', 'el', 'Greek', 'el-GR', 0, 1)");
        Store.ExecSql(Transaction, $"INSERT INTO {Resources} (Id, LanguageId, ResKey, ResValue) VALUES ('CRM-EN-CUSTOMERS', 'CRM-EN', 'Customers', 'Customers')");
        Store.ExecSql(Transaction, $"INSERT INTO {Resources} (Id, LanguageId, ResKey, ResValue) VALUES ('CRM-EL-CUSTOMERS', 'CRM-EL', 'Customers', 'Πελάτες')");
    }

    // ● static public
    /// <summary>
    /// Applies the sample rows and records their installation in one transaction.
    /// </summary>
    static public void Load(DbConnectionInfo Connection)
    {
        const string Entry = "MiniCrm.SampleData.Version";
        DbIni Ini = new(Connection);
        int Version = Ini.ReadInteger(Entry, 0);
        if (Version >= 2)
        {
            return;
        }

        SqlStore Store = new(Connection);
        if (Version == 1)
        {
            Store.ExecSql(Transaction =>
            {
                string SqlText = @"
update SYS_NUMBER_SERIES
set Pattern = 'C-{XXXX}'
where Id = 'CUSTOMER'
    and Pattern = 'C-{0000}'
";
                Store.ExecSql(Transaction, SqlText);
                Ini.WriteInteger(Transaction, Entry, 2);
            });
            return;
        }

        Store.ExecSql(Transaction =>
        {
            Store.ExecSql(Transaction, "insert into ActivityType (Id, Name, DisplayOrder) values (1, 'Call', 10)");
            Store.ExecSql(Transaction, "insert into ActivityType (Id, Name, DisplayOrder) values (2, 'Email', 20)");
            Store.ExecSql(Transaction, "insert into ActivityType (Id, Name, DisplayOrder) values (3, 'Meeting', 30)");
            Store.ExecSql(Transaction, "insert into ActivityType (Id, Name, DisplayOrder) values (4, 'Task', 40)");
            Store.ExecSql(Transaction, "insert into SYS_NUMBER_SERIES (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive) values ('CUSTOMER', 'CUSTOMER', 'Customer Code', 'C-{XXXX}', 0, 3, null, 1)");
            Store.ExecSql(Transaction, "insert into Customer (Id, Code, Name, Email, Phone, Website, City, IsActive, CreatedAt, UpdatedAt, Notes) values ('CUST-001', 'C-0001', 'Acme Services', 'info@acme.example', '+30 210 1000001', 'https://acme.example', 'Athens', 1, :DateValue, :DateValue, 'Sample customer used by the Mini CRM sample.')", new SqlParams().Add("DateValue", new DateTime(2026, 1, 10, 9, 0, 0)));
            Store.ExecSql(Transaction, "insert into Customer (Id, Code, Name, Email, Phone, Website, City, IsActive, CreatedAt, UpdatedAt, Notes) values ('CUST-002', 'C-0002', 'Northwind Trading', 'contact@northwind.example', '+30 2310 100002', 'https://northwind.example', 'Thessaloniki', 1, :DateValue, :DateValue, 'Second sample customer.')", new SqlParams().Add("DateValue", new DateTime(2026, 1, 11, 10, 0, 0)));
            Store.ExecSql(Transaction, "insert into Contact (Id, CustomerId, FirstName, LastName, JobTitle, Email, Phone, IsPrimaryContact, Notes) values ('CONT-001', 'CUST-001', 'Maria', 'Papadopoulou', 'Operations Manager', 'maria@acme.example', '+30 694 1000001', 1, 'Primary Acme contact.')");
            Store.ExecSql(Transaction, "insert into Contact (Id, CustomerId, FirstName, LastName, JobTitle, Email, Phone, IsPrimaryContact, Notes) values ('CONT-002', 'CUST-002', 'Nikos', 'Ioannou', 'Sales Director', 'nikos@northwind.example', '+30 697 1000002', 1, 'Primary Northwind contact.')");
            Store.ExecSql(Transaction, "insert into Activity (Id, CustomerId, ContactId, ActivityDate, ActivityTypeId, Subject, Description, IsClosed) values ('ACT-001', 'CUST-001', 'CONT-001', :DateValue, 1, 'Introductory call', 'Initial sample phone call with Acme.', 1)", new SqlParams().Add("DateValue", new DateTime(2026, 1, 12, 11, 30, 0)));
            Store.ExecSql(Transaction, "insert into Activity (Id, CustomerId, ContactId, ActivityDate, ActivityTypeId, Subject, Description, IsClosed) values ('ACT-002', 'CUST-002', 'CONT-002', :DateValue, 3, 'Product demo', 'Sample meeting activity for Northwind.', 0)", new SqlParams().Add("DateValue", new DateTime(2026, 1, 13, 14, 0, 0)));
            LoadLanguages(Store, Transaction);
            Ini.WriteInteger(Transaction, Entry, 2);
        });
    }
}
