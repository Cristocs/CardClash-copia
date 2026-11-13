using TCG.Shared.Dtos;

namespace TCGLogicServer.Validation;

public static class TradeRules
{
    public const string Proposed = "PROPOSED";
    public const string Accepted = "ACCEPTED";
    public const string Declined = "DECLINED";
    public const string Cancelled = "CANCELLED";
    public const string Completed = "COMPLETED";
    
    // error 400 - the request is wrong

    public static string? CheckOffer(MakeOfferDto offer)
    {
        if (offer.OffererId <= 0)
            return "Invalid user ID";

        if (string.IsNullOrWhiteSpace(offer.CardId))
            return "Pick the card you want to offer";

        if (offer.Quantity < 1)
            return "Quantity must be at least 1";

        return null;
    }
    
    // error 403 - this user not allowed to do it
    //you cant make an offer on your own listing
    public static string? CheckNotOwnListing(TradeListingDto listing, long offererId)
    {
        if(listing.UserId == offererId)
            return "You can't make an offer on your own listing";
        
        return null;
    }

    // only the owner of the listing accepts or declines
    public static string? CheckIsReceiver(TradeDto trade, long userId)
    {
        if (trade.ReceiverId != userId)
            return "Only the owner of the listing can answer this offer";
        return null;
    }
    
    // only the two users in the trade can cancel or confirm it
    public static string? CheckIsParticipant(TradeDto trade, long userId)
    {
        if (trade.OffererId != userId && trade.ReceiverId != userId)
            return "You are not part of this trade";
        return null;
    }
    
    // 409 - trade is not in the right state
    
    // an offer can only be accepted or declined while nobody has answered it yet

    public static string? CheckCanAnswer(TradeDto trade)
    {
        if (trade.Status != Proposed)
            return $"This offer has already been answered (it is {trade.Status})";
        return null;
    }
    
    //either user can cancel while the trade is still pending
    public static string? CheckCanCancel(TradeDto trade)
    {
        if (trade.Status != Proposed && trade.Status != Accepted)
            return $"A {trade.Status} trade can't be cancelled";

        return null;
    }

    //both confirm after swapping the cards in person, each of them only once
    public static string? CheckCanConfirm(TradeDto trade, long userId)
    {
        if (trade.Status != Accepted)
            return "Only an accepted trade can be confirmed";

        bool alreadyConfirmed = userId == trade.OffererId ? trade.OffererConfirmed : trade.ReceiverConfirmed;
        if (alreadyConfirmed)
            return "You have already confirmed this trade";

        return null;
    }
}