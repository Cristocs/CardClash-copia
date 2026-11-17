namespace TCG.Shared.Dtos;

// One Swiss round with its pairings, from GET /api/tournaments/{id}/rounds
public class RoundDto
{
    public long Id { get; set; }
    public long TournamentId { get; set; }
    public int RoundNumber { get; set; }               // shown as "Round 1", "Round 2"...
    public string Status { get; set; } = "";           // PENDING | RUNNING | FINISHED
    public List<MatchDto> Matches { get; set; } = [];
}
