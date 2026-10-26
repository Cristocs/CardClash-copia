using TCG.Shared.Results;
using TCG.Shared.Model;
namespace TCGLogicServer.Validation;

public class DeckValidator
{
    // bad entries get a violation and are skipped with continue
// and good ones get paired with their card for the rules.

    public DeckValidationResult Validate(List <DeckEntries> entries, List<Card> cards, Format format)
    {
        var violations = new List<Violation>();

        var cardsById = cards
            .DistinctBy(c => c.Id)
            .ToDictionary(c => c.Id);
        
        //this means check should return only good entries?
        var goodEntries = CheckEntries(entries, cardsById, violations);
        
        
        // here are the rules
        return new DeckValidationResult { Violations = violations };
    }
    
    private List<(DeckEntries Entry,Card Card )>CheckEntries(
        List <DeckEntries> entries,
        Dictionary<string, Card> cardsById,
        List<Violation> violations)

    {
        var good = new List<(DeckEntries Entry, Card card)>();

        foreach (var entry in entries)
        {
            if (entry.Quantity <= 0)
            {
                violations.Add(new Violation
                {
                    Code = ViolationCodes.BadQuantity,
                    CardIds = [entry.CardId],
                    Message = $"Quantity must be at least 1 (was {entry.Quantity})."
                });
                continue;
            }

            if (!cardsById.TryGetValue(entry.CardId, out var card))
            {
                violations.Add(new Violation
                {
                    Code = ViolationCodes.UnknownCard,
                    CardIds = [entry.CardId],
                    Message = $"Card '{entry.CardId}' does not exist."
                });
                continue;
            }

            good.Add((entry, card));
        }

        return good; 
    }
    
}