namespace TCGLogicServer.Model;

public interface Cards
{
    //Dummy Data ig, im just trying to get shit done quick
    string Series { get; }
    string SetName { get; }
    string SetCode { get; }
    string SetId { get; }
    DateOnly ReleaseDate { get; }
    string Number { get; }
    string CardCode { get; }
    string Name { get; }
    string Supertype { get; }
    string Subtypes { get; }
    string Rarity { get; }
    
    int Id { get; }
}