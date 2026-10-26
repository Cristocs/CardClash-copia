
namespace TCGLogicServer.Model;

public class Deck
{
    public List<Cards> DeckCards { get;  set; } = new();
    public int ownerId;
    public int deckId { get; set; }
    // public bool isValid; // if we have different tournaments formats one deck can be valid in one format and illegal in another .
    public List<DeckEntries> entries { get; set; } = new();
    

    public Deck(int ownerId, int deckId)
    {
        this.ownerId = ownerId;
        this.deckId = deckId;
    }

    
    
    
}