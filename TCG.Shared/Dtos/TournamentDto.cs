namespace TCG.Shared.Dtos;

// What GET /api/tournaments and GET /api/tournaments/{id} return
public class TournamentDto
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public long OrganizerId { get; set; }
    public string FormatId { get; set; } = "";
    public DateTimeOffset StartTime { get; set; }
    public int MaxPlayers { get; set; }
    public string Status { get; set; } = "";   // REGISTRATION | RUNNING | FINISHED
    public long? WinnerId { get; set; }         // null until the final is decided
    public DateTimeOffset CreatedAt { get; set; }
}
