using TCG.Shared.Dtos;

namespace TCGLogicServer.Validation;

// Business rules for tournaments. T3 only stores the data; the rules live here in T2.
public static class TournamentRules
{
    public const string Registration = "REGISTRATION";
    public const string Running = "RUNNING";
    public const string Finished = "FINISHED";

    public static readonly int[] AllowedPlayerCounts = [2, 4, 8, 16, 32, 64];

    // Returns an error message, or null if the new tournament is fine
    public static string? CheckCreate(CreateTournamentDto request, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return "Name is required";

        if (request.OrganizerId <= 0)
            return "Invalid organizer id";

        if (string.IsNullOrWhiteSpace(request.FormatId))
            return "Format is required";

        if (!AllowedPlayerCounts.Contains(request.MaxPlayers))
            return "Max players must be 2, 4, 8, 16, 32 or 64";

        if (request.StartTime <= now)
            return "Start time must be in the future";

        return null;
    }

    // Single elimination only moves forward: REGISTRATION -> RUNNING -> FINISHED.
    // Returns an error message, or null if the change is allowed.
    public static string? CheckStatusChange(string currentStatus, UpdateTournamentStatusDto request)
    {
        var next = request.Status;

        if (next != Registration && next != Running && next != Finished)
            return "Status must be REGISTRATION, RUNNING or FINISHED";

        var allowed = (currentStatus, next) is (Registration, Running) or (Running, Finished);
        if (!allowed)
            return $"A tournament cannot go from {currentStatus} to {next}";

        if (next == Finished && request.WinnerId is null)
            return "A finished tournament needs a winner";

        if (next != Finished && request.WinnerId is not null)
            return "A winner can only be set when the tournament finishes";

        return null;
    }
}
