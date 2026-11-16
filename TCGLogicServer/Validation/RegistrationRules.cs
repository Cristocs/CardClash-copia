using TCG.Shared.Dtos;

namespace TCGLogicServer.Validation;


// business rules for joining a tournament, t3 only stores the registrations
public static class RegistrationRules
{
    public static string? CheckOpen(TournamentDto tournament, List<RegistrationDto> registrations, long userId)
    {
        // can  somebody still join ? returns an error message, or null if yes
        if (tournament.Status != TournamentRules.Registration)
            return "Registration for this tournament is closed";
        
        if(registrations.Any(r => r.UserId == userId))
            return "This user is already registered";
        
        // players who withdrew before the start free up their spot (UC7)
        if(registrations.Count(r => !r.Withdrawn) >= tournament.MaxPlayers)
            return "The tournament is full";
        
        return null;

    }
    // UC7: can this user withdraw? Returns an error message, or null if yes.
    // Only your own registration (the userId is the player who leaves), and not once the tournament is over.
    public static string? CheckWithdraw(TournamentDto tournament, List<RegistrationDto> registrations, long userId)
    {
        if (tournament.Status == TournamentRules.Finished)
            return "The tournament has already finished";

        var registration = registrations.FirstOrDefault(r => r.UserId == userId);
        if (registration is null)
            return "This user is not registered for the tournament";

        if (registration.Withdrawn)
            return "This user has already withdrawn";

        return null;
    }

    //checks that the deck is the users own and that is built for the tournaments format, returns a message or null if deck can be used
    public static string? CheckDeck(DeckDto deck, long userId, TournamentDto tournament)
    {
        if (deck.OwnerId != userId)
            return "This deck belongs to another user";

        if (!string.Equals(deck.FormatId, tournament.FormatId, StringComparison.OrdinalIgnoreCase))
            return $"The deck is for {deck.FormatId}, but the tournament is {tournament.FormatId}";

        return null;
    }
}
