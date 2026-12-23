namespace MiniErp.Lib;

/// <summary>
/// Validates and posts manual accounting journal entries.
/// </summary>
[TypeStore]
public sealed class JournalEntryDataModule : DocumentDataModule
{
    /// <summary>
    /// Recalculates the debit and credit totals for a restored journal draft.
    /// </summary>
    protected override void RecalculateDraft(DataRow ChangedRow, string FieldName)
    {
        UpdateDraftTotals();
    }

    /// <summary>
    /// Sets the manual journal type and accounting date.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        CurrentRow["TradeTypeId"] = (int)TradeType.Accounting;
        CurrentRow["EntryDate"] = DateTime.UtcNow.Date;
    }

    /// <summary>
    /// Updates the totals whenever journal lines are added or removed.
    /// </summary>
    public override void Initialize(ModuleDef Definition)
    {
        base.Initialize(Definition);
        MemTable tblLines = GetTable("JournalEntryLine");
        tblLines.RowChanged += (_, Args) =>
        {
            if (Args.Action == DataRowAction.Add)
            {
                UpdateDraftTotals();
            }
        };
        tblLines.RowDeleted += (_, _) => UpdateDraftTotals();
    }

    /// <summary>
    /// Updates the totals when a line amount changes.
    /// </summary>
    protected override void ColumnChanged(MemTable Table, DataColumnChangeEventArgs Args)
    {
        base.ColumnChanged(Table, Args);
        if (Table.TableName == "JournalEntryLine" && Args.Column.ColumnName is "DebitAmount" or "CreditAmount")
        {
            UpdateDraftTotals();
        }
    }

    /// <summary>
    /// Returns lines still belonging to the journal entry.
    /// </summary>
    IEnumerable<DataRow> ActiveLines()
    {
        return GetTable("JournalEntryLine").Rows.Cast<DataRow>().Where(Row => Row.RowState != DataRowState.Deleted);
    }

    /// <summary>
    /// Calculates debit and credit totals to four decimal places.
    /// </summary>
    void UpdateDraftTotals()
    {
        if (Status == TradeStatus.Draft && State is DataMode.Insert or DataMode.Edit)
        {
            CurrentRow["TotalDebit"] = Math.Round(ActiveLines().Sum(Row => Row.Field<decimal?>("DebitAmount") ?? 0m), 4, MidpointRounding.AwayFromZero);
            CurrentRow["TotalCredit"] = Math.Round(ActiveLines().Sum(Row => Row.Field<decimal?>("CreditAmount") ?? 0m), 4, MidpointRounding.AwayFromZero);
        }
    }

    /// <summary>
    /// Validates balancing and the accounts used by each line.
    /// </summary>
    void ValidateEntry()
    {
        if (Sys.ToBoolean(CurrentRow["IsCancelled"]))
        {
            throw new InvalidOperationException("A cancelled journal entry cannot be saved or posted.");
        }
        DataRow[] Lines = ActiveLines().ToArray();
        if (Lines.Length < 2)
        {
            throw new InvalidOperationException("A journal entry requires at least two lines.");
        }
        for (int Index = 0; Index < Lines.Length; Index++)
        {
            DataRow Line = Lines[Index];
            decimal Debit = Line.Field<decimal?>("DebitAmount") ?? 0m;
            decimal Credit = Line.Field<decimal?>("CreditAmount") ?? 0m;
            if (Debit < 0m || Credit < 0m || (Debit > 0m) == (Credit > 0m))
            {
                throw new InvalidOperationException($"Line {Index + 1} requires exactly one positive debit or credit amount.");
            }
            const string SqlText = @"
select count(*)
from Account
where Id = :Id
    and (IsActive is not null and IsActive <> 0)
    and (IsPosting is not null and IsPosting <> 0)";
            if (Convert.ToInt32(Store.SelectResult(SqlText, 0, new SqlParams().Add("Id", Line["AccountId"]))) != 1)
            {
                throw new InvalidOperationException($"Line {Index + 1} requires an active posting account.");
            }
        }
        decimal TotalDebit = CurrentRow.Field<decimal>("TotalDebit");
        decimal TotalCredit = CurrentRow.Field<decimal>("TotalCredit");
        if (TotalDebit <= 0m || TotalDebit != TotalCredit)
        {
            throw new InvalidOperationException("Journal entry debit and credit totals must be positive and equal.");
        }
    }

    /// <summary>
    /// Assigns the generated line order before checking required fields.
    /// </summary>
    public override void CheckCanCommit(bool Reselect)
    {
        int DisplayOrder = 0;
        foreach (DataRow Line in ActiveLines())
        {
            DisplayOrder++;
            if (Line.Field<int?>("DisplayOrder") != DisplayOrder)
            {
                Line["DisplayOrder"] = DisplayOrder;
            }
        }
        base.CheckCanCommit(Reselect);
    }

    /// <summary>
    /// Validates the draft and applies currency defaults before persistence.
    /// </summary>
    protected override void Committing(bool Reselect)
    {
        base.Committing(Reselect);
        UpdateDraftTotals();
        ValidateEntry();
        object CurrencyId = Store.SelectResult("select Id from Currency order by case when Code = 'EUR' then 0 else 1 end, Code", DBNull.Value);
        foreach (DataRow Line in ActiveLines())
        {
            if (Line.IsNull("CurrencyId"))
            {
                Line["CurrencyId"] = CurrencyId;
            }
            if ((Line.Field<decimal?>("ExchangeRate") ?? 0m) == 0m)
            {
                Line["ExchangeRate"] = 1m;
            }
        }
    }

    /// <summary>
    /// Revalidates a saved journal immediately before posting.
    /// </summary>
    protected override void CheckCanPost()
    {
        base.CheckCanPost();
        ValidateEntry();
    }

    /// <summary>
    /// Opens posted entries generated by other document types as well as manual entries.
    /// </summary>
    protected override bool CanOpenDocument(object RowId)
    {
        const string SqlText = "select count(*) from JournalEntry where Id = :Id and StatusId <> :Draft";
        return base.CanOpenDocument(RowId) || Convert.ToInt32(Store.SelectResult(SqlText, 0,
            new SqlParams().Add("Id", RowId).Add("Draft", (int)TradeStatus.Draft))) == 1;
    }

    /// <summary>
    /// Records final numbering, status and audit fields in the journal schema.
    /// </summary>
    protected override void MarkPosted(DbTransaction Transaction, object DocumentId, string Code)
    {
        Store.ExecSql(Transaction, @"
update JournalEntry
set Code = :Code, StatusId = :Status, IsLocked = 1,
    PostedAt = :Now, PostedBy = :User, ModifiedAt = :Now, ModifiedBy = :User
where Id = :Id", new SqlParams().Add("Id", DocumentId).Add("Code", Code).Add("Status", (int)TradeStatus.Posted)
            .Add("Now", DateTime.UtcNow).Add("User", CurrentUserId));
    }

    /// <summary>Gets the document type for a manual journal entry.</summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("JRN");

    /// <summary>Gets the name of the journal status field.</summary>
    protected override string StatusFieldName => "StatusId";
}
