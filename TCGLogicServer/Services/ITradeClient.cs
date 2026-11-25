using TCG.Shared.Dtos;

namespace TCGLogicServer.Services;

// What T2 can ask about trade listings and trades. Implemented by TradeGrpcClient.
public interface ITradeClient
{
    Task<List<TradeListingDto>> GetOpenListingsAsync(string? cardId);
    Task<List<TradeListingDto>> GetListingsByUserAsync(long userId);
    Task<TradeListingDto> CreateListingAsync(CreateListingDto request);
    Task<TradeListingDto> UpdateListingAsync(long listingId, UpdateListingDto request);
    Task<TradeListingDto> CloseListingAsync(long listingId);
    Task<TradeListingDto?> FindOpenListingAsync(long listingId);

    Task<TradeDto> MakeOfferAsync(TradeListingDto listing, MakeOfferDto offer);
    Task<TradeDto> GetTradeAsync(long tradeId);
    Task<List<TradeDto>> GetTradesByUserAsync(long userId);
    Task<TradeDto> UpdateTradeStatusAsync(long tradeId, string status);
    Task<TradeDto> ConfirmTradeAsync(long tradeId, long userId);
}
