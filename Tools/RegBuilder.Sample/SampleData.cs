namespace RegBuilder.Sample;

/// <summary>
/// Installs a small catalog of reservable sample resources.
/// </summary>
static internal class SampleData
{
    // ● static public
    /// <summary>
    /// Loads sample records once for the current database.
    /// </summary>
    static internal void Load(DbConnectionInfo Connection)
    {
        const string Entry = "RegBuilder.Sample.DataVersion";
        DbIni Ini = new(Connection);
        if (Ini.ReadInteger(Entry, 0) >= 1)
        {
            return;
        }

        SqlStore Store = new(Connection);
        Store.ExecSql(Transaction =>
        {
            Store.ExecSql(Transaction, @"
insert into ResourceCategory (Id, Code, Name, RequiresApproval) values
    ('ROOMS', 'ROOM', 'Rooms', 0),
    ('LAPTOPS', 'LAPTOP', 'Laptops', 1),
    ('PROJECTORS', 'PROJECTOR', 'Projectors', 1)");
            Store.ExecSql(Transaction, @"
insert into Resource (Id, Code, Name, ResourceCategoryId, Capacity) values
    ('ROOM-B', 'ROOM-B', 'Room B', 'ROOMS', 12),
    ('L-03', 'L-03', 'Laptop L-03', 'LAPTOPS', null),
    ('P-07', 'P-07', 'Projector P-07', 'PROJECTORS', null)");
            Ini.WriteInteger(Transaction, Entry, 1);
        });
    }
}
