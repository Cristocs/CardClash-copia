using TCGLogicServer.Validation;

namespace TCGLogicServer.Model;

public class Deck
{
    private List<Cards> DeckCards { get;  set; } = new();
    private int ownerId;
    private int deckId { get; set; }
    private bool isValid;
    private DeckValidation _deckValidation;

    public Deck(int ownerId, int deckId)
    {
        this.ownerId = ownerId;
        this.deckId = deckId;
        isValid = false;
    }

    private  bool  validateDeck( )
    {
        isValid = _deckValidation.ValidateDeck(this);
        return isValid;
    }
    
    
}