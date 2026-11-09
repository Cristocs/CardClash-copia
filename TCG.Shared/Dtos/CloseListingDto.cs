namespace TCG.Shared.Dtos;

// Body of PUT /api/listings/{id}/close
// Only the owner of the listing may close it (checked in T2)
public class CloseListingDto
{
    public long UserId { get; set; }
}