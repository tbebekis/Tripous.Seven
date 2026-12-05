namespace MiniErp.Lib;

/// <summary>
/// Maintains customer selection, address snapshots and sales defaults.
/// </summary>
public abstract class SalesDataModule : TradeDataModule
{
    // ● internal
    /// <summary>
    /// The TinyERP trade type for sales.
    /// </summary>
    internal const int SalesType = 1;

    // ● private
    /// <summary>
    /// Verifies that the selected person has an active customer profile.
    /// </summary>
    void CheckCustomer()
    {
        const string SqlText = @"
select count(*)
from Person P
join PersonRole R on R.PersonId = P.Id
join PersonRoleType T on T.Id = R.RoleTypeId
where P.Id = :Id and P.IsActive = 1 and T.Code = 'CUS'";
        SqlParams Params = new SqlParams().Add("Id", CurrentRow["PersonId"]);
        if (Convert.ToInt32(Store.SelectResult(SqlText, 0, Params)) == 0)
        {
            throw new InvalidOperationException("Select an active customer.");
        }
    }
    /// <summary>
    /// Copies the customer's billing and shipping address snapshots into the draft.
    /// </summary>
    void CopyCustomerAddresses(DataRow Order)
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

    // ● protected
    /// <summary>
    /// Copies customer addresses when the selected customer changes.
    /// </summary>
    protected override void ColumnChanged(MemTable Table, DataColumnChangeEventArgs Args)
    {
        base.ColumnChanged(Table, Args);
        if (State is DataMode.Insert or DataMode.Edit && Table == ItemTable && Args.Column.ColumnName == "PersonId")
        {
            CopyCustomerAddresses(Args.Row);
        }
    }
    /// <summary>
    /// Sets the default sales currency and payment term when configured.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        CurrentRow["CurrencyId"] = Store.SelectResult("select Id from Currency where Code = 'EUR'");
        CurrentRow["PaymentTermId"] = Store.SelectResult("select Id from PaymentTerm where Code = 'NET30' and IsActive = 1");
    }
    /// <summary>
    /// Validates the customer before preparing the commercial draft for saving.
    /// </summary>
    protected override void Committing(bool Reselect)
    {
        CheckCustomer();
        base.Committing(Reselect);
    }

    // ● properties
    /// <summary>
    /// Gets the trade type shared by all sales documents.
    /// </summary>
    protected sealed override int TradeType => SalesType;
}
