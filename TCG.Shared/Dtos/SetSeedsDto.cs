namespace TCG.Shared.Dtos;


// body of PUT /api/tournaments/{id}/seeds
public class SetSeedsDto
{
    public List<SeedDto> Seeds { get; set; } = [];
}