namespace MiniCrm.Lib;

public partial class RegistryVersion1
{
    // ● public
    /// <summary>
    /// Registers locator definitions.
    /// </summary>
    public override void RegisterLocators()
    {
        LocatorDef Locator = DataRegistry.AddLocator("Customer");
        Locator.Source = "Customer";
        Locator.KeyField = "Id";
        Locator.Form = "Customer";
        Locator.Add("Id", DataFieldType.String);
        Locator.Add("Code", DataFieldType.String);
        Locator.Add("Name", DataFieldType.String);
        Locator.AddResultFields("Id", "Code", "Name");
        Locator.AddSearchFields("Code", "Name");

        Locator = DataRegistry.AddLocator("Contact");
        Locator.Source = @"
            select Id, CustomerId, FirstName, LastName
            from Contact
            where CustomerId = :CustomerId";
        Locator.AddParameter("CustomerId", DataFieldType.String, "CustomerId");
        Locator.KeyField = "Id";
        Locator.Form = "Contact";
        Locator.Add("Id", DataFieldType.String);
        Locator.Add("CustomerId", DataFieldType.String);
        Locator.Add("FirstName", DataFieldType.String);
        Locator.Add("LastName", DataFieldType.String);
        Locator.AddResultFields("Id", "FirstName", "LastName");
        Locator.AddSearchFields("FirstName", "LastName");
    }
}
