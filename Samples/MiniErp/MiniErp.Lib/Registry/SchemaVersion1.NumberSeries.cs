namespace MiniErp.Lib;

public partial class SchemaVersion1
{
    /// <summary>
    /// Registers the TinyERP numbering series using Seven pattern tokens.
    /// </summary>
    static void RegisterNumberSeries(SchemaVersion Version)
    {
        string Table = DbConfig.SysNumberSeriesTableName;
        DataTableDef.ValidateIdentifier(Table);
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'BillOfMaterial', 'BillOfMaterial', 'BOM-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'CashAccount', 'CashAccount', 'CASH-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'Company', 'Company', '{{XXXXXX}}', 0, 2, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'FixedAsset', 'FixedAsset', 'AST-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'PersonAddress', 'PersonAddress', 'ADR-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'Product', 'Product', '{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'Project', 'Project', '{{YYYY}}-{{XXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'SalesPerson', 'SalesPerson', '{{XXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'Warehouse', 'Warehouse', 'WH-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'WarehouseLocation', 'WarehouseLocation', 'LOC-{{XXXXXX}}', 0, 1, null, 1)");
    }
}
