namespace TCG.Shared.Dtos;

// a trade between two users , card listed and card offered


public class TradeDto
{
    public long Id { get; set; }
    public long OffererId { get; set; } //user
    public long ReceiverId { get; set; } // owner
    public string Status { get; set; } = ""; // proposed, accepted, cancelled, completed
    public bool OffererConfirmed { get; set; }
    public bool ReceiverConfirmed { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; } // only set when both completed
    public List<TradeItemDto> Items { get; set; } = new();
}