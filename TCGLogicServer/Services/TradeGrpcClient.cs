using System.Globalization;
using TCG.Grpc;
using TCG.Shared.Dtos;

namespace TCGLogicServer.Services;

// Talks to the Java data server (T3) for trading.
// Listings: S1-13 (Cristobal). Trades (#48, Claudiu) add their methods here.
public class TradeGrpcClient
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

    // gRPC message -> DTO for Blazor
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