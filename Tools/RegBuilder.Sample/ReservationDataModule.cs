namespace RegBuilder.Sample;

/// <summary>
/// Supplies application defaults for new reservations and their resource assignments.
/// </summary>
public sealed class ReservationDataModule : DataModule
{
    // ● overridables
    /// <summary>
    /// Starts a draft requested by the signed-in user.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        CurrentRow["RequestedByUserId"] = CurrentUserId;
        CurrentRow["ReservationStatusId"] = (int)ReservationStatus.Draft;
    }
    /// <summary>
    /// Initially assigns a new resource line to the reservation's requester.
    /// </summary>
    protected override void SetDefaultValues(MemTable Table, DataRow Row)
    {
        base.SetDefaultValues(Table, Row);
        if (Table.TableName == "ReservationLine" && Table.Master.CurrentRow is DataRow Reservation
            && Row.IsNull("AssignedToUserId"))
        {
            Row["AssignedToUserId"] = Reservation["RequestedByUserId"];
        }
    }
}
