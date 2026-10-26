using TCG.Shared.Model;
using TCG.Shared.Results;

namespace TCGLogicServer.Validation;

public class DeckValidator
{
    public ValidationResult Validate(List <DeckEntry> entries, List<Card> cards, Format format)
    {
        var violations = new List<Violation>();

        var cardsById = cards
            .DistinctBy(c => c.Id)
            .ToDictionary(c => c.Id);
        
        var goodEntries = CheckEntries(entries, cardsById, violations);
        
        
        // here are the rules
        return new ValidationResult { Violations = violations };
    }
    
}