namespace TCG.Shared.Dtos;

// Body of PUT /api/tournaments/{id}/status
// WinnerId is only sent together with FINISHED
public class UpdateTournamentStatusDto
{
    public string Status { get; set; } = "";
    public long? WinnerId { get; set; }
}
