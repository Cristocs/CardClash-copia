using TCG.Shared.Model;

namespace TCG.Shared.Dtos;

// What GET /api/decks/{id} and GET /api/users/{id}/decks return
public class DeckDto
{
    public long Id { get; set; }
    public long OwnerId { get; set; }
    public string Name { get; set; } = "";
    public string FormatId { get; set; } = "";
    public List<DeckEntries> Cards { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
}