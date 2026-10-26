
using TCGLogicServer.Model;

namespace TCG.Shared.Model;

public class Deck
{
    public int OwnerId { get; set; }
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<DeckEntries> Entries { get; set; } = [];
    
    // entries hold the card and quantity and starts an empty list
    
}