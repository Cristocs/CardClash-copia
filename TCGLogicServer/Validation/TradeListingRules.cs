using TCG.Shared.Dtos;

namespace TCGLogicServer.Validation;

// Business rules for trade listings. T3 only stores the data; the rules live here in T2.
public static class TradeListingRules
{
    public const string Have = "HAVE";
    public const string Want = "WANT";
    public const string Open = "OPEN";
    public const string Closed = "CLOSED";

    public const decimal MaxValue = 99_999_999.99m;   // numeric(10, 2) in the DB

    // Returns an error message, or null if the new listing is fine
    public static string? CheckCreate(CreateListingDto request)
    {
        if (request.UserId <= 0)
            return "Invalid user id";

        if (string.IsNullOrWhiteSpace(request.CardId))
            return "Card id is required";

        if (request.Quantity < 1)
            return "Quantity must be at least 1";

        if (request.Type != Have && request.Type != Want)
            return "Type must be HAVE or WANT";

        if (request.Value < 0 || request.Value > MaxValue)
            return "Value must be between 0 and 99999999.99";

        if (decimal.Round(request.Value, 2) != request.Value)
            return "Value can have at most 2 decimals";

        return null;
    }

    // Filter for GET /api/listings?type=... (null = no filter)
    public static string? CheckTypeFilter(string? type)
    {
        if (type is not null && type != Have && type != Want)
            return "Type must be HAVE or WANT";

        return null;
    }

    // Only the user who created the listing may close it
    public static string? CheckOwner(TradeListingDto listing, long userId)
    {
        if (listing.UserId != userId)
            return "Only the owner can close this listing";

        return null;
    }

    // A closed listing cannot be closed again
    public static string? CheckCanClose(TradeListingDto listing)
    {
        if (listing.Status == Closed)
            return "This listing is already closed";

        return null;
    }
}