namespace TCG.Shared.Dtos;


// what user is sending as an offer
// listing Id comes from URL, t2 looks up the listed card
public class MakeOfferDto
{
    public long OffererId { get; set; }
    public string CardId { get; set; } = ""; // card that they give in exchange
    public int Quantity { get; set; }
}