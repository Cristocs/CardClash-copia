using TCG.Shared.Dtos;

namespace TCGLogicServer.Validation;

// R-38: rules for casual matchmaking (UC11, UC12). T3 only stores availability and requests.
public static class MatchmakingRules
{
    public const string Pending = "PENDING";
    public const string Accepted = "ACCEPTED";
    public const string Declined = "DECLINED";
    public const string Cancelled = "CANCELLED";

    // ── Availability (UC11) ──

    // 3b: every slot needs a format and must end after it starts
    public static string? CheckSlots(List<AvailabilitySlotDto> slots)
    {
        foreach (var slot in slots)
        {
            if (string.IsNullOrWhiteSpace(slot.FormatId))
                return "Pick a format for every time slot";

            if (slot.EndTime <= slot.StartTime)
                return $"The time slot starting {slot.StartTime:dd MMM HH:mm} ends before it starts";
        }
        return null;
    }

    // 3a: overlapping (or touching) slots of the same format become one slot
    public static List<AvailabilitySlotDto> MergeSlots(List<AvailabilitySlotDto> slots)
    {
        var merged = new List<AvailabilitySlotDto>();
        foreach (var group in slots.GroupBy(s => s.FormatId.Trim().ToLowerInvariant()))
        {
            AvailabilitySlotDto? current = null;
            foreach (var slot in group.OrderBy(s => s.StartTime))
            {
                if (current is not null && slot.StartTime <= current.EndTime)
                {
                    if (slot.EndTime > current.EndTime)
                        current.EndTime = slot.EndTime;
                    continue;
                }
                current = new AvailabilitySlotDto
                {
                    FormatId = group.Key,
                    StartTime = slot.StartTime,
                    EndTime = slot.EndTime
                };
                merged.Add(current);
            }
        }
        return merged.OrderBy(s => s.StartTime).ToList();
    }

    // ── Find opponents (UC12 steps 1-2) ──

    public static string? CheckSearch(long userId, string? formatId, DateTimeOffset start, DateTimeOffset end)
    {
        if (userId <= 0)
            return "Invalid user id";

        if (string.IsNullOrWhiteSpace(formatId))
            return "Pick a format";

        if (end <= start)
            return "The end of the search must be after the start";

        return null;
    }

    // ── Match requests (UC12 steps 3-5) ──

    // 400: the request itself is wrong
    public static string? CheckSend(SendMatchRequestDto request, DateTimeOffset now)
    {
        if (request.RequesterId <= 0 || request.OpponentId <= 0)
            return "Invalid user id";

        if (request.RequesterId == request.OpponentId)
            return "You can't send a request to yourself";

        if (string.IsNullOrWhiteSpace(request.FormatId))
            return "Pick a format";

        if (request.ProposedTime <= now)
            return "The proposed time must be in the future";

        return null;
    }

    // 409: the opponent has to be free in that format at that time (UC12 step 2)
    public static string? CheckOpponentAvailable(List<AvailabilitySlotDto> opponentSlots, SendMatchRequestDto request)
    {
        var free = opponentSlots.Any(s =>
            string.Equals(s.FormatId, request.FormatId.Trim(), StringComparison.OrdinalIgnoreCase)
            && s.StartTime <= request.ProposedTime
            && request.ProposedTime < s.EndTime);

        if (!free)
            return "This player is not available in that format at that time";

        return null;
    }

    // 403: only the player who got the request accepts or declines it
    public static string? CheckIsOpponent(MatchRequestDto request, long userId)
    {
        if (request.OpponentId != userId)
            return "Only the player who got this request can answer it";
        return null;
    }

    // 403: only the player who sent the request can cancel it
    public static string? CheckIsRequester(MatchRequestDto request, long userId)
    {
        if (request.RequesterId != userId)
            return "Only the player who sent this request can cancel it";
        return null;
    }

    // 409: a request is answered once
    public static string? CheckIsPending(MatchRequestDto request)
    {
        if (request.Status != Pending)
            return $"This request is already {request.Status.ToLowerInvariant()}";
        return null;
    }

    // 4b: nobody answered before the time slot started
    public static bool IsExpired(MatchRequestDto request, DateTimeOffset now) =>
        request.Status == Pending && request.ProposedTime <= now;
}
