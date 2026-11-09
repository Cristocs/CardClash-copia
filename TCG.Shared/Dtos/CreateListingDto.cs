namespace TCG.Shared.Dtos;

// Body of POST /api/listings
public class CreateListingDto
{
    public long UserId { get; set; }
    public string CardId { get; set; } = "";
    public int Quantity { get; set; } = 1;
    public decimal Value { get; set; }
    public string Type { get; set; } = "HAVE";  // HAVE | WANT
}