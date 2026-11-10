namespace TCG.Shared.Dtos;


// one player registered for a tournament
public class RegistrationDto
{
    public long UserId { get; set; }
    public long DeckId { get; set; }
    public long TournamentId { get; set; }
    public int? Seed { get; set; }    // null until admin sets the seeds
    public int? EliminatedInRound { get; set; } // null until the player finishes round
    public DateTimeOffset RegisteredAt { get; set; }
} 