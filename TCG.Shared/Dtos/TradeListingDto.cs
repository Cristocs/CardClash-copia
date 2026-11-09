namespace TCG.Shared.Dtos;

// What the listing endpoints return: one trade listing
public class TradeListingDto
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string CardId { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Value { get; set; }          // money: decimal, never double
    public string Type { get; set; } = "";      // HAVE | WANT
    public string Status { get; set; } = "";    // OPEN | CLOSED
    public DateTimeOffset CreatedAt { get; set; }
}