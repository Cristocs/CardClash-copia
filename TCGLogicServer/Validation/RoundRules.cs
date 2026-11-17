using TCG.Shared.Dtos;

namespace TCGLogicServer.Validation;

// R-32: rules for rounds, results and ending a tournament (UC8, UC9, UC10).
public static class RoundRules
{
    public const string Pending = "PENDING";
    public const string Running = "RUNNING";
    public const string Finished = "FINISHED";
    public const string Bye = "BYE";

    // UC8: can the next round start? Returns an error message, or null if yes.
    public static string? CheckCanStartRound(TournamentDto tournament, List<RegistrationDto> registrations,
        List<RoundDto> rounds)
    {
        if (tournament.Status == TournamentRules.Finished)
            return "The tournament has already finished";

        if (registrations.Count(r => !r.Withdrawn) < TournamentRules.MinPlayers)
            return $"At least {TournamentRules.MinPlayers} players are needed to start a round";

        return MissingResults(rounds);
    }

    // UC10: can the tournament end?
    public static string? CheckCanFinish(TournamentDto tournament, List<RoundDto> rounds)
    {
        if (tournament.Status != TournamentRules.Running)
            return "Only a running tournament can be ended";

        if (rounds.Count == 0)
            return "Play at least one round before ending the tournament";

        return MissingResults(rounds);
    }

    // UC8 1a / UC10 1a: names the tables of the last round that still have no result
    public static string? MissingResults(List<RoundDto> rounds)
    {
        var last = rounds.MaxBy(r => r.RoundNumber);
        if (last is null)
            return null;

        var tables = last.Matches
            .Where(m => m.Status == Pending)
            .Select(m => m.TableNumber)
            .ToList();
        if (tables.Count == 0)
            return null;

        return $"Round {last.RoundNumber} still has matches without a result (table {string.Join(", ", tables)})";
    }

    // UC9, 400: best of 3, so each player wins 0, 1 or 2 games and only one of them can win 2
    public static string? CheckResult(MatchResultDto result)
    {
        if (result.UserId <= 0)
            return "Invalid user id";

        if (result.Player1Wins is < 0 or > 2 || result.Player2Wins is < 0 or > 2)
            return "Games won must be between 0 and 2 (best of 3)";

        if (result.Player1Wins == 2 && result.Player2Wins == 2)
            return "Both players can't win 2 games";

        return null;
    }

    // UC9, 403: a player in the match enters the result, or an admin does it for them (1a)
    public static string? CheckCanReport(MatchDto match, UserDto user)
    {
        if (user.Role == UserRules.Admin)
            return null;

        if (match.Player1Id != user.Id && match.Player2Id != user.Id)
            return "Only the players in this match or an admin can enter the result";

        return null;
    }

    // UC9, 409: the match must be part of the current round and have no result yet
    public static string? CheckMatchOpen(MatchDto match, RoundDto round)
    {
        if (match.Status == Bye)
            return "A bye has no result to enter";

        if (match.Status != Pending)
            return "This match already has a result";

        if (round.Status != Running)
            return "This round is not being played";

        return null;
    }

    // the player with more games wins; the same number of games is a draw
    public static long? Winner(MatchDto match, MatchResultDto result)
    {
        if (result.Player1Wins > result.Player2Wins)
            return match.Player1Id;

        if (result.Player2Wins > result.Player1Wins)
            return match.Player2Id;

        return null;
    }
}
