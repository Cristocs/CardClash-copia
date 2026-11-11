namespace TCG.Shared.Dtos;

// What the listing endpoints return: one card put up for trade (no value, card for card)
public class TradeListingDto
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string CardId { get; set; } = "";
    public int Quantity { get; set; }
    public string Status { get; set; } = "";    // OPEN | CLOSED
    public DateTimeOffset CreatedAt { get; set; }
}