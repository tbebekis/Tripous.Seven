namespace MiniErp.App;

static public partial class AppHost
{
    // ● private fields
    static DesktopSessionRegistry fSessionRegistry;

    // ● private
    /// <summary>
    /// Selects the desktop forms for the direct database application.
    /// </summary>
    static void RegisterForms()
    {
        SystemFormDefs.RegisterAppUsers(SystemDefs.RegisterAppUsersModule()).Group = "Setup";
        SystemFormDefs.RegisterLanguages(SystemDefs.RegisterLanguagesModule());
        SystemFormDefs.RegisterSysLog(SystemDefs.RegisterSysLogModule());
        SystemFormDefs.RegisterNumberSeries(SystemDefs.RegisterNumberSeriesModule());
        DesktopRegistry.AddForm("Country", TitleKey: "Countries", Module: "Country", Group: "Setup");
        DesktopRegistry.AddForm("Currency", TitleKey: "Currencies", Module: "Currency", Group: "Setup");
        DesktopRegistry.AddForm("CustomerCategory", TitleKey: "Customer Categories", Module: "CustomerCategory", Group: "Sales");
        DesktopRegistry.AddForm("TaxProductGroup", TitleKey: "Product Tax Groups", Module: "TaxProductGroup", Group: "Accounting");
        DesktopRegistry.AddForm("Category", TitleKey: "Product Categories", Module: "Category", Group: "Inventory");
        DesktopRegistry.AddForm("UnitOfMeasure", TitleKey: "Units of Measure", Module: "UnitOfMeasure", Group: "Inventory");
        DesktopRegistry.AddForm("ProductAttributeGroup", TitleKey: "Product Attribute Groups", Module: "ProductAttributeGroup", Group: "Inventory");
        DesktopRegistry.AddForm("ProductGroup", TitleKey: "Product Groups", Module: "ProductGroup", Group: "Inventory");
        FormDef Product = DesktopRegistry.AddForm("Product", TitleKey: "Products", Module: "Product", Group: "Inventory");
        Product.ClassName = typeof(ProductForm).FullName;
        DesktopRegistry.AddForm("TaxOffice", TitleKey: "Tax Offices", Module: "TaxOffice", Group: "Setup");
        DesktopRegistry.AddForm("TaxBusinessGroup", TitleKey: "Business Tax Groups", Module: "TaxBusinessGroup", Group: "Accounting");
        DesktopRegistry.AddForm("PersonRoleType", TitleKey: "Person Role Types", Module: "PersonRoleType", Group: "People");
        DesktopRegistry.AddForm("ContactType", TitleKey: "Contact Types", Module: "ContactType", Group: "Setup");
        DesktopRegistry.AddForm("Person", TitleKey: "People", Module: "Person", Group: "People");
        DesktopRegistry.AddForm("Bank", TitleKey: "Banks", Module: "Bank", Group: "Setup");
        DesktopRegistry.AddForm("Company", TitleKey: "Companies", Module: "Company", Group: "Company");
        DesktopRegistry.AddForm("Warehouse", TitleKey: "Warehouses", Module: "Warehouse", Group: "Inventory");
        DesktopRegistry.AddForm("PaymentTerm", TitleKey: "Payment Terms", Module: "PaymentTerm", Group: "Sales");
        DesktopRegistry.AddForm("PaymentMethod", TitleKey: "Payment Methods", Module: "PaymentMethod", Group: "Sales");
        DesktopRegistry.AddForm("CostCenter", TitleKey: "Cost Centers", Module: "CostCenter", Group: "Company");
        DesktopRegistry.AddForm("Project", TitleKey: "Projects", Module: "Project", Group: "Projects");
        DesktopRegistry.AddForm("PriceListType", TitleKey: "Price List Types", Module: "PriceListType", Group: "Sales");
        DesktopRegistry.AddForm("TaxJurisdiction", TitleKey: "Tax Jurisdictions", Module: "TaxJurisdiction", Group: "Accounting");
        FormDef SalesOrder = DesktopRegistry.AddForm("SalesOrder", TitleKey: "Sales Orders", Module: "SalesOrder", Group: "Sales");
        SalesOrder.ClassName = typeof(SalesOrderForm).FullName;
        DesktopRegistry.Forms.UpdateReferences();
    }
    /// <summary>
    /// Shows a registered data form in the content area.
    /// </summary>
    /// <param name="Cmd">The command.</param>
    /// <returns>The shown form.</returns>
    static object ShowForm(Command Cmd, UserContext Context)
    {
        string Name = Cmd.Definition.Form;
        FormDef Form = fSessionRegistry.FindForm(Name)
            ?? throw new KeyNotFoundException($"Form '{Name}' was not found.");
        DataModule Module = fSessionRegistry.FindModule(Form.Module).Create(Context);
        return ContentHandler.ShowDataForm(DataFormContext.CreateWithDataSource(Name, Module, MainWindow, fSessionRegistry));
    }
}
