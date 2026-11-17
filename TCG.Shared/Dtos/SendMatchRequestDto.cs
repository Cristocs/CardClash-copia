namespace TCG.Shared.Dtos;

// Body of POST /api/match-requests (UC12)
public class SendMatchRequestDto
{
    public long RequesterId { get; set; }
    public long OpponentId { get; set; }
    public string FormatId { get; set; } = "standard";
    public DateTimeOffset ProposedTime { get; set; }
}
