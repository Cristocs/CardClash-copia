using TCG.Shared.Dtos;

namespace TCGLogicServer.Validation;

// R-39: rules for managing formats (UC3). T3 only stores them.
public static class FormatRules
{
    // UC3 4b: returns an error message, or null if the format is fine
    public static string? CheckFormat(SaveFormatDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Id))
            return "The format needs a name";

        if (request.DeckSize <= 0)
            return "The deck size must be more than 0";

        if (request.MaxCopies <= 0)
            return "The maximum number of copies must be more than 0";

        if (request.MaxAceSpec < 0)
            return "The maximum number of ACE SPEC cards can't be negative";

        // regulation marks are single letters, e.g. H, I, J
        if (request.LegalMarks.Any(m => m.Trim().Length != 1 || !char.IsLetter(m.Trim()[0])))
            return "Every regulation mark must be one letter, e.g. H";

        return null;
    }

    // UC3 2a: a format can't change while a running tournament uses it
    public static string? CheckNotInUse(string formatId, List<TournamentDto> runningTournaments)
    {
        var inUse = runningTournaments.FirstOrDefault(t =>
            string.Equals(t.FormatId, formatId.Trim(), StringComparison.OrdinalIgnoreCase));

        if (inUse is not null)
            return $"The running tournament \"{inUse.Name}\" uses this format; change it after the tournament ends";

        return null;
    }
}
