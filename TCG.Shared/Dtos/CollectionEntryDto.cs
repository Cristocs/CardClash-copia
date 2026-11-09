namespace TCG.Shared.Dtos;

// One card in a user's collection
public class CollectionEntryDto
{
    public string CardId { get; set; } = "";
    public int Quantity { get; set; }
}