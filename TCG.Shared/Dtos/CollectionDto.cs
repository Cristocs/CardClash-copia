namespace TCG.Shared.Dtos;

// What GET /api/users/{userId}/collection returns
public class CollectionDto
{
    public long UserId { get; set; }
    public List<CollectionEntryDto> Entries { get; set; } = [];
}