namespace RegBuilder.Sample;

/// <summary>
/// Defines the reservation lifecycle described in the case study.
/// </summary>
public enum ReservationStatus
{
    Draft = 1,
    Submitted,
    Approved,
    Rejected,
    InUse,
    Completed,
    Cancelled,
}
