namespace TCG.Shared.Dtos;

// Body of PUT /api/users/{userId}/availability. Replaces all the user's slots;
// an empty list means the user is not shown in searches any more (UC11 3c).
public class SetAvailabilityDto
{
    public List<AvailabilitySlotDto> Slots { get; set; } = [];
}
