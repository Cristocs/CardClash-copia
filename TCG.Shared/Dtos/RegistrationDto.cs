namespace TCG.Shared.Dtos;

// one player registered for a tournament, with their Swiss record so far
public class RegistrationDto
{
    public long UserId { get; set; }
    public long DeckId { get; set; }
    public long TournamentId { get; set; }
    public int Wins { get; set; }          // a bye counts as a win
    public int Losses { get; set; }
    public int Draws { get; set; }
    public bool Withdrawn { get; set; }    // true once they left the tournament
    public DateTimeOffset RegisteredAt { get; set; }
}