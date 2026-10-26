using TCG.Shared.Model;

namespace TCG.Shared.Results;

public class DeckValidationResult
{
    public List<Violation> Violations { get; set; } = [];
    public bool IsValid => Violations.Count == 0;
    
    // "=>" this is a computed property so its calculated every time its being read, so it is never wrong
}