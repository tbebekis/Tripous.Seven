namespace MiniErp.Lib;

public partial class RegistryVersion1
{
    // ● private
    /// <summary>
    /// Registers a lookup for active people with the supplied role.
    /// </summary>
    static void RegisterPersonLocator(string Name, string RoleCode)
    {
        LocatorDef Locator = DataRegistry.AddLocator(Name);
        Locator.Source = $@"
select P.Id, P.Code, P.Name
from Person P
inner join PersonRole PR on PR.PersonId = P.Id
inner join PersonRoleType PRT on PRT.Id = PR.RoleTypeId
where P.IsActive = 1
  and PRT.Code = '{RoleCode}'";
        Locator.KeyField = "Id";
        Locator.Form = "Person";
        Locator.Add("Id", DataFieldType.String);
        Locator.Add("Code", DataFieldType.String);
        Locator.Add("Name", DataFieldType.String);
        Locator.AddResultFields("Id", "Code", "Name");
        Locator.AddSearchFields("Code", "Name");
    }

    // ● public
    /// <summary>
    /// Registers locators for business partners and products.
    /// </summary>
    public override void RegisterLocators()
    {
        RegisterPersonLocator("Supplier", "SUP");
        RegisterPersonLocator("Employee", "EMP");
        RegisterPersonLocator("Customer", "CUS");
        RegisterPersonLocator("Manager", "MGR");

        LocatorDef Product = DataRegistry.AddLocator("Product");
        Product.Source = "select Id, Code, Name, Barcode, IconName from Product where IsActive = 1";
        Product.KeyField = "Id";
        Product.Form = "Product";
        Product.Add("Id", DataFieldType.String);
        Product.Add("Code", DataFieldType.String);
        Product.Add("Name", DataFieldType.String);
        Product.Add("Barcode", DataFieldType.String);
        Product.Add("IconName", DataFieldType.String);
        Product.AddResultFields("Id", "Code", "Name", "Barcode");
        Product.AddSearchFields("Code", "Name", "Barcode");
    }
}
