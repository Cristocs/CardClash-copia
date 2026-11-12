namespace TCG.Shared.Dtos;

// Body of POST /api/tournaments
public class CreateTournamentDto
{
    public string Name { get; set; } = "";
    public long OrganizerId { get; set; }
    public string FormatId { get; set; } = "standard";
    public DateTimeOffset StartTime { get; set; }
    public int MaxPlayers { get; set; } = 8;    // any number from 2 (Swiss)
}
