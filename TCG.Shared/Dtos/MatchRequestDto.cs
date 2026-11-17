namespace TCG.Shared.Dtos;

// A casual game request between two users (UC12)
public class MatchRequestDto
{
    public long Id { get; set; }
    public long RequesterId { get; set; }
    public long OpponentId { get; set; }
    public string FormatId { get; set; } = "";
    public DateTimeOffset ProposedTime { get; set; }
    public string Status { get; set; } = "";     // PENDING | ACCEPTED | DECLINED | CANCELLED
    public DateTimeOffset CreatedAt { get; set; }
}
