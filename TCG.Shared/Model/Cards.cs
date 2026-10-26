namespace TCGLogicServer.Model;

public record Cards
{
    //from json, fields
    public int Id { get; init; }
    public string Name { get; init; }
    public string Supertype { get; init; }       // "Pokemonn", "Trainer", "Energy"
    public List<string> Subtypes { get; init; }  // e.g. ["Basic", "ex"], ["Item", "ACE SPEC"]
    public string? RegulationMark { get; init; }        // "G", "H"... null if the card has none

    public string Series { get; init; } 
    public string SetName { get; init; }
    public string SetCode { get; init; }
    public string SetId { get; init; } 
    public DateOnly ReleaseDate { get; init; }
    public string Number { get; init; } 
    public string CardCode { get; init; } 
    public string Rarity { get; init; } 
}