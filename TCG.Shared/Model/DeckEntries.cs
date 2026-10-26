namespace TCG.Shared.Model;

public class DeckEntries
{

    public string CardId { get; set; } = "";
    public int Quantity { get; set; }
    
    // "" means it can't be null
    // string cause "sv1-25" is a card id so no int 
}