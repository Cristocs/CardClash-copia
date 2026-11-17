namespace TCG.Shared.Dtos;

// Body of PUT /api/tournaments/{id}/matches/{matchId}/result (UC9)
// The winner is the player with more games; the same number of games is a draw.
public class MatchResultDto
{
    public long UserId { get; set; }            // a player in the match, or an admin
    public int Player1Wins { get; set; }
    public int Player2Wins { get; set; }
}
