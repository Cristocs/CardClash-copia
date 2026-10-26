using TCG.Shared.Model;
using TCG.Shared.Results;
using TCGLogicServer.Model;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Tests;

[TestFixture]
public class DeckValidatorTests
{
    private readonly DeckValidator _validator = new();
    private readonly Format _standard = new() { Name = "Standard", AllowedRegulationMarks = ["H", "I"] };

    // test cards with the demo deck IDs, only the fields the rules use
    private readonly List<Card> _cards =
    [
        Pokemon("me5-48", "Pikachu", "I"),
        Pokemon("me5-101", "Pikachu", "I"),    // other printing, same name -> counts together
        Pokemon("sv1-166", "Old Pokémon", "G"), // rotated
        AceSpec("sv5-153", "H"),
        AceSpec("sv8pt5-116", "H"),
        BasicEnergy("sve-7"),
    ];

    [Test]
    public void ValidDeck_HasNoViolations()
    {
        var result = Validate(("me5-48", 4), ("sv5-153", 1), ("sve-7", 55));
        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public void FiveCopiesAcrossPrintings_IsTooManyCopies()
    {
        var result = Validate(("me5-48", 3), ("me5-101", 2), ("sv5-153", 1), ("sve-7", 54));
        AssertHasViolation(result, ViolationCodes.TooManyCopies);
    }

    [Test]
    public void RotatedCard_IsIllegalRegulationMark()
    {
        var result = Validate(("me5-48", 4), ("sv5-153", 1), ("sv1-166", 1), ("sve-7", 54));
        AssertHasViolation(result, ViolationCodes.IllegalRegulationMark);
    }

    [Test]
    public void TwoAceSpecs_IsViolation()
    {
        var result = Validate(("me5-48", 4), ("sv5-153", 1), ("sv8pt5-116", 1), ("sve-7", 54));
        AssertHasViolation(result, ViolationCodes.TooManyAceSpecs);
    }

    [Test]
    public void NoBasicPokemon_IsViolation()
    {
        var result = Validate(("sv5-153", 1), ("sve-7", 59));
        AssertHasViolation(result, ViolationCodes.NoBasicPokemon);
    }

    [Test]
    public void UnknownCard_IsViolation()
    {
        var result = Validate(("me5-48", 4), ("sv5-153", 1), ("abc-999", 1), ("sve-7", 54));
        AssertHasViolation(result, ViolationCodes.UnknownCard);
    }

    [Test]
    public void FiftyNineCards_IsWrongDeckSize()
    {
        var result = Validate(("me5-48", 4), ("sv5-153", 1), ("sve-7", 54));
        AssertHasViolation(result, ViolationCodes.WrongDeckSize);
    }

    [Test]
    public void ZeroQuantity_IsBadQuantity()
    {
        var result = Validate(("me5-48", 0), ("sv5-153", 1), ("sve-7", 59));
        AssertHasViolation(result, ViolationCodes.BadQuantity);
    }

    // ── helpers ──
    private DeckValidationResult Validate(params (string Id, int Qty)[] cards) =>
        _validator.Validate(
            cards.Select(c => new DeckEntries { CardId = c.Id, Quantity = c.Qty }).ToList(),
            _cards, _standard);

    // shows which codes were actually found if the test fails
    private static void AssertHasViolation(DeckValidationResult result, string code) =>
        Assert.That(result.Violations.Select(v => v.Code), Does.Contain(code));

    private static Card Pokemon(string id, string name, string mark) =>
        new() { Id = id, Name = name, Supertype = "Pokémon", Subtypes = ["Basic"], RegulationMark = mark };

    private static Card AceSpec(string id, string mark) =>
        new() { Id = id, Name = $"Ace Spec {id}", Supertype = "Trainer", Subtypes = ["Item", "ACE SPEC"], RegulationMark = mark };

    private static Card BasicEnergy(string id) =>
        new() { Id = id, Name = "Basic Energy", Supertype = "Energy", Subtypes = ["Basic"] };
    
    
    //whatever
}