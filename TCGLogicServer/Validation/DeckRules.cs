using TCG.Shared.Dtos;

namespace TCGLogicServer.Validation;

// Checks for saving a deck. The format rules (60 cards, max 4 copies and so on)
// are in DeckValidator and run when a deck is used to register for a tournament
public static class DeckRules
{
    // Returns an error message, or null if the deck can be saved
    public static string? CheckCreate(CreateDeckDto request)
    {
        if (request.OwnerId <= 0)
            return "Invalid owner id";

        if (string.IsNullOrWhiteSpace(request.Name))
            return "Deck name is required";

        if (string.IsNullOrWhiteSpace(request.FormatId))
            return "Format is required";

        if (request.Cards.Count == 0)
            return "A deck needs at least one card";

        if (request.Cards.Any(c => string.IsNullOrWhiteSpace(c.CardId)))
            return "Every card needs a cardId";

        if (request.Cards.Any(c => c.Quantity <= 0))
            return "Every card needs a quantity of at least 1";

        var duplicate = request.Cards
            .GroupBy(c => c.CardId.Trim())
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            return $"Card {duplicate.Key} is listed twice";

        return null;
    }
}