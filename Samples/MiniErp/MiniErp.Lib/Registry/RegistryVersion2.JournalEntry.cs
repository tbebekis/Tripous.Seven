namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    /// <summary>Registers manual and generated journal entries and their lines.</summary>
    static void RegisterJournalEntry()
    {
        string SqlText = $@"
select
   JournalEntry.Id,
   JournalEntry.Code,
   JournalEntry.DocumentTypeId,
   JournalEntry.TradeTypeId,
   case
      when JournalEntry.TradeTypeId = 0 then 'None'
      when JournalEntry.TradeTypeId = 1 then 'Sales'
      when JournalEntry.TradeTypeId = 2 then 'Purchases'
      when JournalEntry.TradeTypeId = 3 then 'Warehouse'
      when JournalEntry.TradeTypeId = 4 then 'Financial'
      when JournalEntry.TradeTypeId = 5 then 'Accounting'
      else ''
   end as TradeType,
   JournalEntry.StatusId,
   case
      when JournalEntry.StatusId = 0 then 'None'
      when JournalEntry.StatusId = 1 then 'Draft'
      when JournalEntry.StatusId = 2 then 'Posted'
      when JournalEntry.StatusId = 3 then 'Cancelled'
      when JournalEntry.StatusId = 4 then 'Completed'
      else ''
   end as TradeStatus,
   JournalEntry.EntryDate,
   JournalEntry.DocumentDate,
   JournalEntry.IsLocked,
   JournalEntry.IsCancelled,
   JournalEntry.TotalDebit,
   JournalEntry.TotalCredit,
   JournalEntry.SourceModule,
   JournalEntry.SourceTable,
   JournalEntry.SourceId,
   JournalEntry.DocumentCode,
   JournalEntry.CancelledDocumentId,
   JournalEntry.CancellationDocumentId,
   JournalEntry.CreatedAt,
   CreatedBy.UserName as CreatedBy,
   JournalEntry.ModifiedAt,
   ModifiedBy.UserName as ModifiedBy,
   JournalEntry.PostedAt,
   PostedBy.UserName as PostedBy,
   JournalEntry.CancelledAt,
   CancelledBy.UserName as CancelledBy,
   DocumentType.Code as DocumentType__Code,
   DocumentType.Name as DocumentType__Name,
   COALESCE(CancelledDocument.Code, '') as CancelledDocument__Code,
   COALESCE(CancellationDocument.Code, '') as CancellationDocument__Code
from
  JournalEntry
    left join JournalEntry CancelledDocument on CancelledDocument.Id = JournalEntry.CancelledDocumentId
    left join JournalEntry CancellationDocument on CancellationDocument.Id = JournalEntry.CancellationDocumentId
    left join DocumentType DocumentType on DocumentType.Id = JournalEntry.DocumentTypeId
    left join {DbConfig.SysAppUserTableName} CreatedBy on CreatedBy.Id = JournalEntry.CreatedBy
    left join {DbConfig.SysAppUserTableName} ModifiedBy on ModifiedBy.Id = JournalEntry.ModifiedBy
    left join {DbConfig.SysAppUserTableName} PostedBy on PostedBy.Id = JournalEntry.PostedBy
    left join {DbConfig.SysAppUserTableName} CancelledBy on CancelledBy.Id = JournalEntry.CancelledBy
";
        ModuleDef Module = DataRegistry.AddModule("JournalEntry", TitleKey: "Journal Entries",
            ClassName: typeof(JournalEntryDataModule).FullName, ListSelectSql: SqlText);
        Module.CodeProvider = "DRAFT-JournalEntry";
        TableDef tblTop = Module.Table;
        tblTop.Name = "JournalEntry";
        tblTop.KeyField = "Id";
        tblTop.FieldGroups.AddRange(["Totals", "Source", "Document", "Relations", "Audit", "Notes"]);
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddString("DocumentTypeId", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).LookupSource = "DocumentType";
        tblTop.AddInteger("TradeTypeId", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("0").LookupSource = nameof(TradeType);
        tblTop.AddInteger("StatusId", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("1").LookupSource = nameof(TradeStatus);
        tblTop.AddDate("EntryDate", Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddDate("DocumentDate", Flags: FieldFlags.ReadOnlyUI).SetNullable(true);
        tblTop.AddBoolean("IsLocked", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("false");
        tblTop.AddBoolean("IsCancelled", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("false");
        tblTop.AddDecimal("TotalDebit", Decimals: 4, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("0").SetGroup("Totals");
        tblTop.AddDecimal("TotalCredit", Decimals: 4, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("0").SetGroup("Totals");
        tblTop.AddString("SourceModule", MaxLength: 64, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Source");
        tblTop.AddString("SourceTable", MaxLength: 64, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Source");
        tblTop.AddString("SourceId", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI | FieldFlags.Hidden).SetNullable(true).SetGroup("Source");
        tblTop.AddString("DocumentCode", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Document");
        tblTop.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo().SetGroup("Notes");
        tblTop.AddString("CancelledDocumentId", MaxLength: 40, TitleKey: "Cancels Document", Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Relations").Locator = "JournalEntry";
        tblTop.AddString("CancellationDocumentId", MaxLength: 40, TitleKey: "Cancelled By Document", Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Relations").Locator = "JournalEntry";
        tblTop.AddDateTime("CreatedAt", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetGroup("Audit");
        tblTop.AddString("CreatedBy", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetGroup("Audit").LookupSource = DbConfig.SysAppUserTableName;
        tblTop.AddDateTime("ModifiedAt", Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Audit");
        tblTop.AddString("ModifiedBy", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Audit").LookupSource = DbConfig.SysAppUserTableName;
        tblTop.AddDateTime("PostedAt", Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Audit");
        tblTop.AddString("PostedBy", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Audit").LookupSource = DbConfig.SysAppUserTableName;
        tblTop.AddDateTime("CancelledAt", Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Audit");
        tblTop.AddString("CancelledBy", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Audit").LookupSource = DbConfig.SysAppUserTableName;
        TableDef tblCancelledDocument = tblTop.AddJoin("CancelledDocumentId", "JournalEntry", "CancelledDocument", "Id");
        tblCancelledDocument.AddId("Id").SetNullable(false);
        tblCancelledDocument.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblCancelledDocument.AddString("DocumentCode", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Document");
        TableDef tblCancellationDocument = tblTop.AddJoin("CancellationDocumentId", "JournalEntry", "CancellationDocument", "Id");
        tblCancellationDocument.AddId("Id").SetNullable(false);
        tblCancellationDocument.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblCancellationDocument.AddString("DocumentCode", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Document");
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("CancelledAt", FieldName: "CancelledAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("CancelledBy", FieldName: "CancelledBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CreatedAt", FieldName: "CreatedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("CreatedBy", FieldName: "CreatedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("DocumentCode", FieldName: "DocumentCode", FilterDataType: DataFieldType.String);
        Select.AddFilter("DocumentDate", FieldName: "DocumentDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("DocumentType__Code", FieldName: "DocumentType__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("DocumentType__Name", FieldName: "DocumentType__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("EntryDate", FieldName: "EntryDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("IsCancelled", FieldName: "IsCancelled", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("IsLocked", FieldName: "IsLocked", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("ModifiedAt", FieldName: "ModifiedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("ModifiedBy", FieldName: "ModifiedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("PostedAt", FieldName: "PostedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("PostedBy", FieldName: "PostedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("SourceModule", FieldName: "SourceModule", FilterDataType: DataFieldType.String);
        Select.AddFilter("SourceTable", FieldName: "SourceTable", FilterDataType: DataFieldType.String);
        Select.AddFilter("TotalCredit", FieldName: "TotalCredit", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("TotalDebit", FieldName: "TotalDebit", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("TradeStatus", FieldName: "TradeStatus", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeType", FieldName: "TradeType", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancelledDocument__Code", FieldName: "CancelledDocument__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancellationDocument__Code", FieldName: "CancellationDocument__Code", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentTypeId"] = DataColumnType.Text;
        Select.ColumnTypes["TradeTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeType"] = DataColumnType.Text;
        Select.ColumnTypes["StatusId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeStatus"] = DataColumnType.Text;
        Select.ColumnTypes["EntryDate"] = DataColumnType.Date;
        Select.ColumnTypes["DocumentDate"] = DataColumnType.Date;
        Select.ColumnTypes["IsLocked"] = DataColumnType.Boolean;
        Select.ColumnTypes["IsCancelled"] = DataColumnType.Boolean;
        Select.ColumnTypes["TotalDebit"] = DataColumnType.Currency;
        Select.ColumnTypes["TotalCredit"] = DataColumnType.Currency;
        Select.ColumnTypes["SourceModule"] = DataColumnType.Text;
        Select.ColumnTypes["SourceTable"] = DataColumnType.Text;
        Select.ColumnTypes["SourceId"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentCode"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledDocumentId"] = DataColumnType.Text;
        Select.ColumnTypes["CancellationDocumentId"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledDocument__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CancellationDocument__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CreatedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["CreatedBy"] = DataColumnType.Text;
        Select.ColumnTypes["ModifiedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["ModifiedBy"] = DataColumnType.Text;
        Select.ColumnTypes["PostedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["PostedBy"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["CancelledBy"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Code"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Name"] = DataColumnType.Text;
        TableDef tblJournalEntryLine = tblTop.AddDetail("JournalEntryLine", "Id", "JournalEntryId");
        tblJournalEntryLine.KeyField = "Id";
        tblJournalEntryLine.AddId("Id").SetNullable(false);
        tblJournalEntryLine.AddString("JournalEntryId", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required).SetNullable(false);
        tblJournalEntryLine.AddInteger("DisplayOrder", Flags: FieldFlags.Hidden | FieldFlags.Required).SetNullable(false);
        tblJournalEntryLine.AddString("AccountId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "Account";
        tblJournalEntryLine.AddDecimal("DebitAmount", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        tblJournalEntryLine.AddDecimal("CreditAmount", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        tblJournalEntryLine.AddString("CurrencyId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "Currency";
        tblJournalEntryLine.AddDecimal("ExchangeRate", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("1");
        tblJournalEntryLine.AddString("ReferenceNo", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        tblJournalEntryLine.AddString("Remarks", MaxLength: 512, Flags: FieldFlags.None).SetNullable(true);
        tblJournalEntryLine.AddString("SourceModule", MaxLength: 64, Flags: FieldFlags.None).SetNullable(true);
        tblJournalEntryLine.AddString("SourceTable", MaxLength: 64, Flags: FieldFlags.None).SetNullable(true);
        tblJournalEntryLine.AddString("SourceId", MaxLength: 40, Flags: FieldFlags.Hidden).SetNullable(true);
    }
}
