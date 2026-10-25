using TCGLogicServer.Model;

namespace TCGLogicServer.Validation;

public class DeckValidation
{
    private Deck _deck;

    public DeckValidation(Deck deck)
    {
        _deck = deck;
    }

    public  bool ValidateDeck(Deck deck)
    {
        // Validation logic here
        return true;
    }
}