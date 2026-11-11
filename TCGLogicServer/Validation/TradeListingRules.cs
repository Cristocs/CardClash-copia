using TCG.Shared.Dtos;

namespace TCGLogicServer.Validation;

// Business rules for trade listings (UC13, UC14). T3 only stores the data; the rules live here in T2.
public static class TradeListingRules
{
    public const string Open = "OPEN";
    public const string Closed = "CLOSED";

    // Returns an error message, or null if the new listing is fine
    public static string? CheckCreate(CreateListingDto request)
    {
        if (request.UserId <= 0)
            return "Invalid user id";

        return CheckCardAndQuantity(request.CardId, request.Quantity);
    }

    // UC14: same checks as creating
    public static string? CheckUpdate(UpdateListingDto request)
    {
        if (request.UserId <= 0)
            return "Invalid user id";

        return CheckCardAndQuantity(request.CardId, request.Quantity);
    }

    // Only the user who created the listing may change or close it
    public static string? CheckOwner(TradeListingDto listing, long userId)
    {
        if (listing.UserId != userId)
            return "Only the owner can change this listing";

        return null;
    }

    // A closed listing cannot be edited or closed again
    public static string? CheckIsOpen(TradeListingDto listing)
    {
        if (listing.Status != Open)
            return "This listing is already closed";

        return null;
    }

    private static string? CheckCardAndQuantity(string cardId, int quantity)
    {
        if (string.IsNullOrWhiteSpace(cardId))
            return "Card id is required";

        if (quantity < 1)
            return "Quantity must be at least 1";

        return null;
    }
}