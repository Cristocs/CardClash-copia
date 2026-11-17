namespace TCG.Shared.Dtos;

// One line of the standings, from GET /api/tournaments/{id}/standings
public class StandingDto
{
    public int Rank { get; set; }
    public long UserId { get; set; }
    public string Username { get; set; } = "";
    public int Points { get; set; }              // win 3, draw 1, loss 0 (a bye counts as a win)
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int Draws { get; set; }
    public int OpponentPoints { get; set; }      // tiebreaker: the points of everyone they played
    public bool Withdrawn { get; set; }
}
