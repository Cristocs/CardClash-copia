namespace TCG.Shared.Dtos;

// Body of POST /api/formats and PUT /api/formats/{id} (UC3, admins only)
public class SaveFormatDto
{
    public long UserId { get; set; }                      // the admin making the change
    public string Id { get; set; } = "";
    public int DeckSize { get; set; } = 60;
    public int MaxCopies { get; set; } = 4;
    public int MaxAceSpec { get; set; } = 1;
    public List<string> LegalMarks { get; set; } = [];
}
