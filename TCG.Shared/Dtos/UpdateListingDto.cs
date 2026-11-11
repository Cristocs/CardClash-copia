namespace TCG.Shared.Dtos;

// Body of PUT /api/listings/{id} (UC14: edit an open listing)
// UserId must be the owner of the listing (checked in T2)
public class UpdateListingDto
{
    public long UserId { get; set; }
    public string CardId { get; set; } = "";
    public int Quantity { get; set; } = 1;
}