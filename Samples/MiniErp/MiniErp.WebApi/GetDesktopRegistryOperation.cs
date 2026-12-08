namespace MiniErp.WebApi;

/// <summary>
/// Returns the definitions used by the remote desktop session.
/// </summary>
[RemoteOperation("App.GetDesktopRegistry")]
internal sealed class GetDesktopRegistryOperation : RemoteOperation
{
    // ● private fields
    static readonly JsonSerializerOptions fClientOptions = Json.CreateJsonOptions(Formatted: false,
        ExcludeProperties:
        [
            "SqlText", "ConnectionName", "ClassName", "ProviderClassName", "DesktopControlClassName",
            "WebViewName", "WebForm", "Source", "OrderBy", "EnumTypeName", "Tag", "Expression", "DefaultValue",
            "Value", "Value2",
        ]);

    // ● public
    /// <summary>
    /// Exports the desktop forms available to the authenticated user and their data definitions.
    /// </summary>
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        AppUser User = UserContext?.CurrentUser;
        if (User?.IsActive != true)
        {
            return new RemoteResponse { IsSuccess = false, ErrorText = "An active session is required." };
        }

        (string Name, string Group, bool IsReadOnly)[] FormDefinitions =
        [
            ("SysAppUsers", "System", false),
            ("SysLang", "System", false),
            ("SysLog", "System", true),
            ("SysNumberSeries", "Setup", false),
            ("SalesOrder", "Sales", false),
            ("SalesDeliveryNote", "Sales", false),
            ("SalesInvoice", "Sales", false),
            ("CustomerReceipt", "Finance", false),
            ("SalesReturn", "Sales", false),
            ("SalesCreditNote", "Sales", false),
            ("SalesCancellation", "Sales", false),
            ("CustomerReceiptCancellation", "Finance", false),
            ("PurchaseOrder", "Purchases", false),
            ("PurchaseDeliveryNote", "Purchases", false),
            ("PurchaseInvoice", "Purchases", false),
            ("SupplierPayment", "Finance", false),
            ("PurchaseReturn", "Purchases", false),
            ("PurchaseCreditNote", "Purchases", false),
            ("PurchaseCancellation", "Purchases", false),
            ("SupplierPaymentCancellation", "Finance", false),
            ("StockTrade", "Inventory", false),
            ("StockCount", "Inventory", false),
            ("StockBalance", "Inventory", true),
            ("StockMovement", "Inventory", true),
            ("StockReservation", "Inventory", true),
            ("JournalEntry", "Accounting", false),
            ("Account", "Accounting", false),
            ("FinanceBalance", "Finance", true),
            ("FinanceMovement", "Finance", true),
            ("Asset", "Assets", false),
            ("FixedAsset", "Assets", false),
            ("Person", "People", false),
            ("Product", "Inventory", false),
            ("Warehouse", "Inventory", false),
            ("Category", "Inventory", false),
            ("ProductGroup", "Inventory", false),
            ("UnitOfMeasure", "Inventory", false),
            ("PersonRoleType", "People", false),
            ("ContactType", "Setup", false),
            ("AssetCategory", "Assets", false),
            ("AssetLocation", "Assets", false),
            ("AssetDepreciationMethod", "Assets", false),
            ("DocumentType", "Setup", false),
            ("Country", "Setup", false),
            ("Currency", "Setup", false),
            ("TaxOffice", "Setup", false),
            ("TaxRate", "Setup", false),
            ("Bank", "Setup", false),
            ("Company", "Company", false),
            ("FiscalYear", "Company", false),
            ("CostCenter", "Company", false),
            ("Project", "Projects", false),
            ("CustomerCategory", "Sales", false),
            ("DiscountCategory", "Sales", false),
            ("SalesPerson", "Sales", false),
            ("PaymentTerm", "Sales", false),
            ("PaymentMethod", "Sales", false),
            ("PriceListType", "Sales", false),
            ("PriceList", "Sales", false),
            ("SupplierCategory", "Purchases", false),
            ("Carrier", "Purchases", false),
            ("ProductAttributeGroup", "Inventory", false),
            ("ProductBrand", "Inventory", false),
            ("ProductDimension", "Inventory", false),
            ("StockReason", "Inventory", false),
            ("TaxProductGroup", "Accounting", false),
            ("TaxBusinessGroup", "Accounting", false),
            ("TaxJurisdiction", "Accounting", false),
            ("TaxClause", "Accounting", false),
            ("TaxRule", "Accounting", false),
            ("ExpenseCategory", "Accounting", false),
            ("CashAccount", "Finance", false),
        ];
        var Available = FormDefinitions
            .Select(Form => (Definition: DataRegistry.Modules.Get(Form.Name), Form.Group, Form.IsReadOnly))
            .Where(Form => Form.Definition.CanAccess(User)).ToArray();
        ModuleDef[] Modules = Available.Select(Form => Form.Definition).ToArray();
        FieldDef[] Fields = Modules.SelectMany(Module => EnumerateFields(Module.Table)).ToArray();
        var Forms = Available.Select(Form => new
        {
            Form.Definition.Name,
            Form.Definition.TitleKey,
            Form.Group,
            Form.IsReadOnly,
            Module = Form.Definition.Name,
        });
        var Packet = new
        {
            Forms,
            Modules,
            Lookups = Fields.Where(Field => Field.IsLookup).Select(Field => Field.LookupSource)
                .Distinct(StringComparer.OrdinalIgnoreCase).Select(DataRegistry.Lookups.Get),
            Locators = Fields.Where(Field => Field.IsLocator).Select(Field => Field.Locator)
                .Distinct(StringComparer.OrdinalIgnoreCase).Select(DataRegistry.Locators.Get),
        };

        RemoteResponse Result = new();
        Result["Commands"] = MiniErpCommands.Create(Desktop: true).ToArray();
        Result["UserLevel"] = User.UserLevel.ToString();
        Result["CultureCode"] = User.CultureCode;
        Result["CanAdminister"] = User.IsAdmin || User.IsGod;
        Result["Registry"] = JsonSerializer.SerializeToElement(Packet, fClientOptions);
        return Result;
    }

    // ● private
    /// <summary>
    /// Enumerates the fields that can contribute references to a desktop form.
    /// </summary>
    static IEnumerable<FieldDef> EnumerateFields(TableDef Table)
    {
        foreach (FieldDef Field in Table.Fields)
        {
            yield return Field;
        }
        foreach (TableDef Detail in Table.Details)
        {
            foreach (FieldDef Field in EnumerateFields(Detail))
            {
                yield return Field;
            }
        }
    }
}
