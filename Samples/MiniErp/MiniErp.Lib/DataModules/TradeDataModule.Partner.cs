namespace MiniErp.Lib;

public abstract partial class TradeDataModule
{
    // ● private
    /// <summary>
    /// Verifies that the selected person has the required active partner role.
    /// </summary>
    void CheckPartner()
    {
        const string SqlText = @"
select count(*)
from Person P
join PersonRole R on R.PersonId = P.Id
join PersonRoleType T on T.Id = R.RoleTypeId
where P.Id = :Id and P.IsActive = 1 and T.Code = :Role";
        SqlParams Params = new SqlParams().Add("Id", CurrentRow["PersonId"]).Add("Role", PartnerRole);
        if (Convert.ToInt32(Store.SelectResult(SqlText, 0, Params)) == 0)
        {
            throw new InvalidOperationException($"Select an active {PartnerTitle}.");
        }
    }
    /// <summary>
    /// Copies the partner's billing and shipping address snapshots into the draft.
    /// </summary>
    void CopyPartnerAddresses(DataRow Order)
    {
        const string SqlText = @"
select Name, AddressLine1, AddressLine2, City, Region, PostalCode, CountryId, AddressTypeId, IsDefault
from PersonAddress
where PersonId = :PersonId
order by IsDefault desc, Code, Id";
        SqlParams Params = new SqlParams().Add("PersonId", Order["PersonId"]);
        using (DataTable tblAddresses = Store.Select(SqlText, Params))
        {
            DataRow[] Addresses = tblAddresses.Rows.Cast<DataRow>().ToArray();
            DataRow Main = Addresses.FirstOrDefault(Row => Convert.ToInt32(Row["AddressTypeId"]) == (int)AddressType.Main)
                ?? Addresses.FirstOrDefault();
            CopyAddress(Order, "Billing", Addresses.FirstOrDefault(Row =>
                Convert.ToInt32(Row["AddressTypeId"]) == (int)AddressType.Billing) ?? Main);
            CopyAddress(Order, "Shipping", Addresses.FirstOrDefault(Row =>
                Convert.ToInt32(Row["AddressTypeId"]) == (int)AddressType.Shipping) ?? Main);
        }
    }
    /// <summary>
    /// Copies address values within the limits of the document columns.
    /// </summary>
    static void CopyAddress(DataRow Order, string Prefix, DataRow Address)
    {
        foreach (string Name in new[] { "Name", "AddressLine1", "AddressLine2", "City", "Region", "PostalCode", "CountryId" })
        {
            DataColumn Column = Order.Table.Columns[Prefix + Name];
            object Value = Address?[Name] ?? DBNull.Value;
            if (Value is string Text && Column.MaxLength > 0 && Text.Length > Column.MaxLength)
            {
                Value = Text[..Column.MaxLength];
            }
            Order[Column] = Value;
        }
    }

    /// <summary>
    /// Refreshes the partner tax classification and address snapshots.
    /// </summary>
    void SetPartner(DataRow Row)
    {
        Row["TaxBusinessGroupId"] = Store.SelectResult("select TaxBusinessGroupId from Person where Id = :Id", DBNull.Value,
            new SqlParams().Add("Id", Row["PersonId"]));
        CopyPartnerAddresses(Row);
    }

    /// <summary>
    /// Sets the default branch, currency and payment term when configured.
    /// </summary>
    void SetPartnerDefaults()
    {
        CurrentRow["BranchId"] = Store.SelectResult(
            "select Id from CompanyBranch where CompanyId = :Id and IsPrimary = 1 and IsActive = 1 order by Code", DBNull.Value,
            new SqlParams().Add("Id", SystemSchema.DefaultCompanyId)) ?? DBNull.Value;
        CurrentRow["CurrencyId"] = Store.SelectResult("select Id from Currency where Code = 'EUR'");
        CurrentRow["PaymentTermId"] = Store.SelectResult("select Id from PaymentTerm where Code = 'NET30' and IsActive = 1");
    }
    /// <summary>
    /// Gets the required person role for this trade family.
    /// </summary>
    protected abstract string PartnerRole { get; }

    /// <summary>
    /// Gets the user-facing name of the required partner.
    /// </summary>
    protected abstract string PartnerTitle { get; }
}
