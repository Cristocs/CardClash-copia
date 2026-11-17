namespace TCG.Shared.Dtos;

// One pairing in a round. Best of 3.
public class MatchDto
{
    public long Id { get; set; }
    public long RoundId { get; set; }
    public int TableNumber { get; set; }
    public long Player1Id { get; set; }
    public long? Player2Id { get; set; }        // null = bye
    public int Player1Wins { get; set; }        // games won
    public int Player2Wins { get; set; }
    public long? WinnerId { get; set; }         // null = draw or not played yet
    public string Status { get; set; } = "";    // PENDING | BYE | FINISHED
}
