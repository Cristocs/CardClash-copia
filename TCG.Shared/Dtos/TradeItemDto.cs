namespace TCG.Shared.Dtos;


// one card per trade
public class TradeItemDto
{
    public long FromUserId { get; set; }
    public string CardId { get; set; } = "";
    public long? ListingId { get; set; }
    public int Quantity { get; set; }
    
    
}