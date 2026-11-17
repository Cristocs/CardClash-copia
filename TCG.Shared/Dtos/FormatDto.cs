namespace TCG.Shared.Dtos;

// A format with its deck rules (UC3), from GET /api/formats
public class FormatDto
{
    public string Id { get; set; } = "";                 // "standard"
    public int DeckSize { get; set; }
    public int MaxCopies { get; set; }
    public int MaxAceSpec { get; set; }
    public List<string> LegalMarks { get; set; } = [];   // e.g. ["H", "I", "J"]
}
