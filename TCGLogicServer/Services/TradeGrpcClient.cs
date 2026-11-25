using System.Globalization;
using TCG.Grpc;
using TCG.Shared.Dtos;

namespace TCGLogicServer.Services;

// Talks to the Java data server (T3) for trading.
// Listings: S1-13 (Cristobal). Trades (r33, Claudiu)
public class TradeGrpcClient : ITradeClient
{
    private readonly TradeService.TradeServiceClient _client;

    public TradeGrpcClient(TradeService.TradeServiceClient client)
    {
        _client = client;
    }

    // ── Listings ──

    // cardId null = every card
    public async Task<List<TradeListingDto>> GetOpenListingsAsync(string? cardId)
    {
        var request = new ListOpenListingsRequest();
        if (cardId is not null)
            request.CardId = cardId;

        var response = await _client.ListOpenListingsAsync(request);
        return response.Listings.Select(ToDto).ToList();
    }

    public async Task<List<TradeListingDto>> GetListingsByUserAsync(long userId)
    {
        var response = await _client.ListListingsByUserAsync(new IdRequest { Id = userId });
        return response.Listings.Select(ToDto).ToList();
    }

    public async Task<TradeListingDto> CreateListingAsync(CreateListingDto request)
    {
        var response = await _client.CreateListingAsync(new CreateListingRequest
        {
            UserId = request.UserId,
            CardId = request.CardId.Trim(),
            Quantity = request.Quantity
        });
        return ToDto(response);
    }

    // UC14: change the card and the quantity of an open listing
    public async Task<TradeListingDto> UpdateListingAsync(long listingId, UpdateListingDto request)
    {
        var response = await _client.UpdateListingAsync(new UpdateListingRequest
        {
            ListingId = listingId,
            CardId = request.CardId.Trim(),
            Quantity = request.Quantity
        });
        return ToDto(response);
    }

    public async Task<TradeListingDto> CloseListingAsync(long listingId)
    {
        var response = await _client.CloseListingAsync(new IdRequest { Id = listingId });
        return ToDto(response);
    }
//t3 does not have "get one listing" call so we search for it in the opened listings
// returns null if it does not exist or it is already closed
    public async Task<TradeListingDto?> FindOpenListingAsync(long listingId)
    {
        var open = await GetOpenListingsAsync(null);
        return open.FirstOrDefault(l => l.Id == listingId);
    }
    
    // uc15 - trading a card

    public async Task<TradeDto> MakeOfferAsync(TradeListingDto listing, MakeOfferDto offer)
    {
        var request = new CreateTradeRequest
        {
            OffererId = offer.OffererId,
            ReceiverId = listing.UserId
        };

        // the card from the listing given by the owner
        request.Items.Add(new TradeItemMessage
        {
            FromUserId = listing.UserId,
            CardId = listing.CardId,
            ListingId = listing.Id,
            Quantity = listing.Quantity
        });
        
        // card that offerer gives in exchange
        request.Items.Add(new TradeItemMessage
        {
            FromUserId = offer.OffererId,
            CardId = offer.CardId.Trim(),
            Quantity = offer.Quantity
        });
        
        var response = await _client.CreateTradeAsync(request);
        return ToTradeDto(response);
    }

    // every trade the user is in, as an offerer or as an receiver, newest first
    public async Task<TradeDto> GetTradeAsync(long tradeId)
    {
        var response = await _client.GetTradeAsync(new IdRequest { Id = tradeId });
        return ToTradeDto(response);
    }
    
    public async Task<List<TradeDto>> GetTradesByUserAsync(long userId)
    {
        var response = await _client.ListTradesByUserAsync(new IdRequest { Id = userId });
        return response.Trades.Select(ToTradeDto).ToList();
    }

    // accepted , declined or cancelled
    public async Task<TradeDto> UpdateTradeStatusAsync(long tradeId, string status)
    {
        var response = await _client.UpdateTradeStatusAsync(new UpdateTradeStatusRequest
        {
            TradeId = tradeId,
            Status = status
        });
        return ToTradeDto(response);
    }

    // one user says the cards were swapped, t3 completes the trade when both have
    public async Task<TradeDto> ConfirmTradeAsync(long tradeId, long userId)
    {
        var response = await _client.ConfirmTradeAsync(new ConfirmTradeRequest
        {
            TradeId = tradeId,
            UserId = userId
        });
        return ToTradeDto(response);
    }

    // turns a trade from t3 into a DTO for blazor
    private static TradeDto ToTradeDto(TradeResponse t) => new()
    {
        Id = t.Id,
        OffererId = t.OffererId,
        ReceiverId = t.ReceiverId,
        Status = t.Status,
        OffererConfirmed = t.OffererConfirmed,
        ReceiverConfirmed = t.ReceiverConfirmed,
        CreatedAt = DateTimeOffset.Parse(t.CreatedAt, CultureInfo.InvariantCulture),
        CompletedAt = t.HasCompletedAt
            ? DateTimeOffset.Parse(t.CompletedAt, CultureInfo.InvariantCulture)
            : null,
        Items = t.Items.Select(ToTradeItemDto).ToList()
    };

    private static TradeItemDto ToTradeItemDto(TradeItemMessage i) => new()
    {
        FromUserId = i.FromUserId,
        CardId = i.CardId,
        ListingId = i.HasListingId ? i.ListingId : null,
        Quantity = i.Quantity
    };

    // turns a listing from t3 into a dto for blazor
    private static TradeListingDto ToDto(ListingResponse l) => new()
    {
        Id = l.Id,
        UserId = l.UserId,
        CardId = l.CardId,
        Quantity = l.Quantity,
        Status = l.Status,
        CreatedAt = DateTimeOffset.Parse(l.CreatedAt, CultureInfo.InvariantCulture)
    };
}