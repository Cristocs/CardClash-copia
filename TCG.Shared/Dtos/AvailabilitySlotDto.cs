namespace TCG.Shared.Dtos;

// One time slot when a user wants to play a format casually (UC11)
public class AvailabilitySlotDto
{
    public long Id { get; set; }                 // 0 for a new slot
    public string FormatId { get; set; } = "standard";
    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset EndTime { get; set; }
}
