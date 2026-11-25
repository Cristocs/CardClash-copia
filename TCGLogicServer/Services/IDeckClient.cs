using TCG.Shared.Dtos;

namespace TCGLogicServer.Services;

// What T2 can ask about decks. Implemented by DeckGrpcClient.
public interface IDeckClient
{
    Task<DeckDto> CreateDeckAsync(CreateDeckDto request);
    Task<DeckDto> GetDeckAsync(long deckId);
    Task<List<DeckDto>> GetDecksByOwnerAsync(long ownerId);
}
