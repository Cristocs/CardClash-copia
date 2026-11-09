namespace TCG.Shared.Dtos;

// Body of POST /api/tournaments
public class CreateTournamentDto
{
    public string Name { get; set; } = "";
    public long OrganizerId { get; set; }
    public string FormatId { get; set; } = "standard";
    public DateTimeOffset StartTime { get; set; }
    public int MaxPlayers { get; set; } = 8;    // 2, 4, 8, 16, 32 or 64
}
