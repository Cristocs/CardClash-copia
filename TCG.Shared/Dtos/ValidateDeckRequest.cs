using TCG.Shared.Model;

namespace TCG.Shared.Dtos;

public class ValidateDeckRequest
{
    public string Format { get; set; } = "";
    public List<DeckEntries> Cards { get; set; } = [];
}