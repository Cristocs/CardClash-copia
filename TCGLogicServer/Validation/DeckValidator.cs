using System.ComponentModel.DataAnnotations;
using TCG.Shared.Results;
using TCGLogicServer.Model;

namespace TCGLogicServer.Validation;

public class DeckValidator
{
    public DeckValidationResult Validate(List <DeckEntries> entries, List<Cards> cards, Format format)
    {
        var violations = new List<Violation>();

        var cardsById = cards
            .DistinctBy(c => c.Id)
            .ToDictionary(c => c.Id);
        
        //this means check should return only good entries?
        var goodEntries = entries.CheckEntries(entries, cardsById, violations);
        
        
        // here are the rules
        return new DeckValidationResult { Violations = violations };
    }
    
}