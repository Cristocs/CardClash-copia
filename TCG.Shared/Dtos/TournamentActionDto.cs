namespace TCG.Shared.Dtos;

// Who starts the next round or ends the tournament (must be an admin)
public class TournamentActionDto
{
    public long UserId { get; set; }
}
