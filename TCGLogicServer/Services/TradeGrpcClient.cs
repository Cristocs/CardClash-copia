using System.Globalization;
using TCG.Grpc;
using TCG.Shared.Dtos;

namespace TCGLogicServer.Services;

// Talks to the Java data server (T3) for trading.
// S1-13 (Cristobal): listings. S1-14 (trades) and S1-15 (ratings) add their methods here.
public class TradeGrpcClient
{
    private readonly TradeService.TradeServiceClient _client;

    public TradeGrpcClient(TradeService.TradeServiceClient client)
    {
        _client = client;
    }

    // ── Listings (S1-13) ──

    // cardId / type null = no filter
    public async Task<List<TradeListingDto>> GetOpenListingsAsync(string? cardId, string? type)
    {
        var request = new ListOpenListingsRequest();
        if (cardId is not null)
            request.CardId = cardId;
        if (type is not null)
            request.Type = type;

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
            Quantity = request.Quantity,
            Value = request.Value.ToString("0.00", CultureInfo.InvariantCulture),  // money as text: "12.50"
            Type = request.Type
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
        Value = decimal.Parse(l.Value, CultureInfo.InvariantCulture),
        Type = l.Type,
        Status = l.Status,
        CreatedAt = DateTimeOffset.Parse(l.CreatedAt, CultureInfo.InvariantCulture)
    };
}