namespace TCG.Shared.Dtos;

// Another user who is free at the time asked for (UC12)
public class OpponentDto
{
    public long UserId { get; set; }
    public string Username { get; set; } = "";
    public string FormatId { get; set; } = "";
    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset EndTime { get; set; }
}
