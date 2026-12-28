namespace MiniErp.Lib;

public abstract partial class TradeDataModule
{
    /// <summary>
    /// Creates an unsaved trade document from the untransformed quantities of a posted document.
    /// </summary>
    protected TradeDataModule CreateTransformedDocument(string TargetModuleName, params string[] SourceQuantityFields)
    {
        if (Status != TradeStatus.Posted || HasChanges())
        {
            throw new InvalidOperationException("Select a saved, posted source document.");
        }

        TradeDataModule Source = (TradeDataModule)ModuleDef.Create(UserContext);
        if (!Source.Edit(Id) || Source.Status != TradeStatus.Posted || Sys.ToBoolean(Source.CurrentRow["IsCancelled"]))
        {
            throw new InvalidOperationException("Only a posted, uncancelled document can be transformed.");
        }

        if (SourceQuantityFields.Length == 0)
        {
            SourceQuantityFields = ["ExecutedQuantity"];
        }

        TradeDataModule Target = (TradeDataModule)DataRegistry.Modules.Get(TargetModuleName).Create(UserContext);
        try
        {
            Target.Insert();
            CopyDocumentFields(Source.CurrentRow, Target.CurrentRow,
                ["PersonId", "BranchId", "WarehouseId", "CurrencyId", "ExchangeRate", "PriceListTypeId", "PaymentMethodId", "PaymentTermId",
                    "ProjectId", "CostCenterId", "ExternalRef", "Remarks"]);
            string Partner = TradeType == (int)MiniErp.Common.TradeType.Purchases ? "Supplier" : "Customer";
            CopyDocumentFields(Source.CurrentRow, Target.CurrentRow, [$"{Partner}__Code", $"{Partner}__Name"]);
            foreach (string Prefix in new[] { "Billing", "Shipping" })
            {
                CopyDocumentFields(Source.CurrentRow, Target.CurrentRow,
                    new[] { "Name", "AddressLine1", "AddressLine2", "City", "Region", "PostalCode", "CountryId" }.Select(Field => Prefix + Field));
            }
            CopyDocumentFields(Source.CurrentRow, Target.CurrentRow,
                ["TaxBusinessGroupId", "OriginTaxJurisdictionId", "DestinationTaxJurisdictionId"]);
            Target.CurrentRow["SourceId"] = Source.Id;
            Target.CurrentRow["Source__Code"] = Source.CurrentRow["Code"];

            MemTable tblLines = Target.GetTable("TradeLine");
            bool FullCancellation = Target is SalesCancellationDataModule or PurchaseCancellationDataModule;
            foreach (DataRow SourceLine in Source.GetTable("TradeLine").Rows.Cast<DataRow>().OrderBy(Row => Row.Field<int>("DisplayOrder")))
            {
                decimal Quantity = RemainingQuantity(SourceLine, SourceQuantityFields);
                if (Quantity <= 0)
                {
                    continue;
                }

                DataRow Line = tblLines.NewRow();
                CopyDocumentFields(SourceLine, Line,
                    ["ProductId", "ProductCode", "ProductName", "TaxProductGroupId", "Description", "UnitOfMeasureId", "UnitOfMeasureName", "UnitRatio", "LineTypeId", "UnitPrice", "DiscountPercent"]);
                Line["SourceTradeLineId"] = SourceLine["Id"];
                Line["SourceTradeLine__ProductCode"] = SourceLine["ProductCode"];
                Line["SourceTradeLine__ProductName"] = SourceLine["ProductName"];
                Line["SourceTradeLine__UnitOfMeasureName"] = SourceLine["UnitOfMeasureName"];
                Line["WarehouseId"] = SourceLine.IsNull("WarehouseId") ? Source.CurrentRow["WarehouseId"] : SourceLine["WarehouseId"];
                Line["Quantity"] = Quantity;
                if (FullCancellation)
                {
                    // A rounded percentage cannot always reproduce the original discount.
                    Line["GrossAmount"] = SourceLine["GrossAmount"];
                    Line["DiscountAmount"] = SourceLine["DiscountAmount"];
                }
                tblLines.Rows.Add(Line);
            }
            if (tblLines.Rows.Count == 0)
            {
                throw new InvalidOperationException("The source document has no remaining quantity to transform.");
            }
            string DiscountField = FullCancellation ? "DiscountAmount" : "DiscountPercent";
            Target.CurrentRow[DiscountField] = Source.CurrentRow[DiscountField];
            Target.RecalculateAmounts(Target.CurrentRow, DiscountField);
            return Target;
        }
        catch
        {
            Target.Cancel();
            throw;
        }
    }

    /// <summary>
    /// Copies selected field values without copying lifecycle or identity fields.
    /// </summary>
    static void CopyDocumentFields(DataRow Source, DataRow Target, IEnumerable<string> Fields)
    {
        foreach (string Field in Fields)
        {
            Target[Field] = Source[Field];
        }
    }

    /// <summary>
    /// Returns the quantity left to transform on a source line.
    /// </summary>
    protected static decimal RemainingQuantity(DataRow Line, IReadOnlyList<string> UsedFields)
    {
        return Line.Field<decimal>("Quantity") - UsedFields.Sum(Field => Line.Field<decimal>(Field));
    }

    /// <summary>
    /// Records transformed quantities under locks and rejects stale or mismatched source lines.
    /// </summary>
    protected void UpdateSourceQuantities(DbTransaction Transaction, string SourceDocumentCode, string QuantityField)
    {
        DataTableDef.ValidateIdentifier(QuantityField);
        object SourceId = CurrentRow["SourceId"];
        object SourceTypeId = Store.SelectResult(Transaction,
            "select Id from DocumentType where Code = :Code", null, new SqlParams().Add("Code", SourceDocumentCode));
        DataRow SourceDocument = LockRow(Transaction, "Trade", SourceId);
        if (SourceDocument == null || !Equals(SourceDocument["DocumentTypeId"], SourceTypeId)
            || Convert.ToInt32(SourceDocument["TradeStatusId"]) != (int)TradeStatus.Posted || Sys.ToBoolean(SourceDocument["IsCancelled"]))
        {
            throw new InvalidOperationException("Only a posted, uncancelled source document can be transformed.");
        }

        foreach (IGrouping<string, DataRow> Group in GetTable("TradeLine").Rows.Cast<DataRow>()
            .GroupBy(Line => Line.Field<string>("SourceTradeLineId")).OrderBy(Group => Group.Key, StringComparer.Ordinal))
        {
            DataRow Source = string.IsNullOrEmpty(Group.Key) ? null : LockRow(Transaction, "TradeLine", Group.Key);
            if (Source == null || !Equals(Source["TradeId"], SourceId) ||
                Group.Any(Line => !Equals(Line["ProductId"], Source["ProductId"])
                    || (!Source.IsNull("UnitOfMeasureId") && !Equals(Line["UnitOfMeasureId"], Source["UnitOfMeasureId"]))))
            {
                throw new InvalidOperationException("Document lines must match the source lines.");
            }
            decimal Used = Convert.ToDecimal(Source[QuantityField]) + Group.Sum(Line => Line.Field<decimal>("Quantity"));
            if (Used > Convert.ToDecimal(Source["Quantity"]))
            {
                throw new InvalidOperationException("Quantity exceeds the remaining quantity on the source line.");
            }
            Store.ExecSql(Transaction, $"update TradeLine set {QuantityField} = :Quantity where Id = :Id",
                new SqlParams().Add("Quantity", Used).Add("Id", Group.Key));
        }
    }

    /// <summary>
    /// Completes a source order once all of its lines have been fulfilled.
    /// </summary>
    protected void CompleteSourceOrder(DbTransaction Transaction, string SourceDocumentCode)
    {
        if (CurrentRow.IsNull("SourceId"))
        {
            return;
        }
        UpdateSourceQuantities(Transaction, SourceDocumentCode, "ExecutedQuantity");
        SqlParams Params = new SqlParams().Add("Id", CurrentRow["SourceId"]);
        if (Convert.ToInt32(Store.SelectResult(Transaction,
            "select count(*) from TradeLine where TradeId = :Id and Quantity > ExecutedQuantity", 0, Params)) == 0)
        {
            Store.ExecSql(Transaction, @"
update Trade set TradeStatusId = :Status, ModifiedAt = :ModifiedAt, ModifiedBy = :ModifiedBy
where Id = :Id", Params.Add("Status", (int)TradeStatus.Completed)
                .Add("ModifiedAt", DateTime.UtcNow).Add("ModifiedBy", CurrentUserId));
        }
    }

    /// <summary>
    /// Indicates whether the loaded document still has quantities available for transformation.
    /// </summary>
    protected bool CanTransformQuantity(string UsedField)
    {
        return Status == TradeStatus.Posted && !HasChanges() &&
            !Sys.ToBoolean(CurrentRow["IsCancelled"]) &&
            GetTable("TradeLine").Rows.Cast<DataRow>().Any(Line => Line.RowState != DataRowState.Deleted && RemainingQuantity(Line, [UsedField]) > 0);
    }
}
