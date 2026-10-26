using TCG.Shared.Results;
using TCG.Shared.Model;

namespace TCGLogicServer.Validation;

public class DeckValidator
{
    private const int DeckSize = 60;
    private const int MaxCopies = 4;
    private const int MaxAceSpecs = 1;

    public DeckValidationResult Validate(List<DeckEntries> entries, List<Card> cards, Format format)
    {
        var violations = new List<Violation>();

        var cardsById = cards
            .DistinctBy(c => c.Id)
            .ToDictionary(c => c.Id);

        var goodEntries = CheckEntries(entries, cardsById, violations);


        CheckDeckSize(goodEntries, violations);
        CheckMaxCopies(goodEntries, violations);
        CheckRegulationMarks(goodEntries, format, violations);
        CheckHasBasicPokemon(goodEntries, violations);
        CheckAceSpecs(goodEntries, violations);
        return new DeckValidationResult { Violations = violations };
    }

    // bad entries get a violation and are skipped with continue
// and good ones get paired with their card for the rules.
    private List<(DeckEntries Entry, Card Card )> CheckEntries(
        List<DeckEntries> entries,
        Dictionary<string, Card> cardsById,
        List<Violation> violations)

    {
        var good = new List<(DeckEntries Entry, Card Card)>();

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

    //Sum adds up all quantities, no card id cause this is taken as a whole deck.
    private void CheckDeckSize(List<(DeckEntries Entry, Card Card)> entries, List<Violation> violations)
    {
        var total = entries.Sum(e => e.Entry.Quantity);

        if (total != DeckSize)
        {
            violations.Add(new Violation
            {
                Code = ViolationCodes.WrongDeckSize,
                Message = $"Deck has {total} cards, must be exactly {DeckSize}"
            });
        }
    }

    //Checks for max copies 
    private void CheckMaxCopies(List<(DeckEntries Entry, Card Card)> entries, List<Violation> violations)
    {
        var groups = entries
            .Where(e => !IsBasicEnergy(e.Card))
            .GroupBy(e => e.Card.Name);

        foreach (var group in groups)
        {
            var copies = group.Sum(e => e.Entry.Quantity);

            if (copies > MaxCopies)
            {
                violations.Add(new Violation
                {
                    Code = ViolationCodes.TooManyCopies,
                    CardIds = group.Select(e => e.Entry.CardId).Distinct().ToList(),
                    Message = $"{group.Key} : {copies} copies, max is {MaxCopies}"
                });
            }
        }
    }

    //Checks if the deck is in the regulation marks
    private void CheckRegulationMarks(List<(DeckEntries Entry, Card Card)> entries, Format format,
        List<Violation> violations)
    {
        foreach (var (entry, card) in entries)
        {
            if (IsBasicEnergy(card)) continue;

            if (card.RegulationMark is null || !format.AllowedRegulationMarks.Contains(card.RegulationMark))
            {
                violations.Add(new Violation
                {
                    Code = ViolationCodes.IllegalRegulationMark,
                    CardIds = [entry.CardId],
                    Message = $"{card.Name} (mark {card.RegulationMark ?? "none"}) is not legal in {format.Name}."
                });
            }
        }
    }

    // checks for at least a basic Pokémon, deck cant be valid without one 
    private void CheckHasBasicPokemon(List<(DeckEntries Entry, Card Card)> entries, List<Violation> violations)
    {
        var hasBasic = entries.Any(e => IsPokemon(e.Card) && e.Card.Subtypes.Contains("Basic"));

        if (!hasBasic)
        {
            violations.Add(new Violation
            {
                Code = ViolationCodes.NoBasicPokemon,
                Message = "Deck needs at least one Basic Pokémon."
            });
        }
    }
    
    // ACE SPEC cards are limited to 1 per deck in total, not 1 of each
    private void CheckAceSpecs(List<(DeckEntries Entry, Card Card)> entries, List<Violation> violations)
    {
        var aceSpecs = entries
            .Where(e => e.Card.Subtypes.Contains("ACE SPEC"))
            .ToList();

        var total = aceSpecs.Sum(e => e.Entry.Quantity);

        if (total > MaxAceSpecs)
        {
            violations.Add(new Violation
            {
                Code = ViolationCodes.TooManyAceSpecs,
                CardIds = aceSpecs.Select(e => e.Entry.CardId).Distinct().ToList(),
                Message = $"Deck has {total} ACE SPEC cards, max is {MaxAceSpecs}."
            });
        }
    }


    private static bool IsBasicEnergy(Card card) =>
        card.Supertype == "Energy" && card.Subtypes.Contains("Basic");

    private static bool IsPokemon(Card card) =>
        card.Supertype is "Pokemon" or "Pokémon";
}