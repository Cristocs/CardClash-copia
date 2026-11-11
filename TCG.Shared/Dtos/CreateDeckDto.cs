using TCG.Shared.Model;

namespace TCG.Shared.Dtos;

// Body of POST /api/decks
public class CreateDeckDto
{
    public long OwnerId { get; set; }
    public string Name { get; set; } = "";
    public string FormatId { get; set; } = "standard";
    public List<DeckEntries> Cards { get; set; } = [];
}