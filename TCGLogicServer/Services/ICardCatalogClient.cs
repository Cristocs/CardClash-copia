using TCG.Shared.Dtos;
using TCG.Shared.Model;

namespace TCGLogicServer.Services;

// What T2 can ask about cards and formats. The controllers only know this interface
// (Dependency Inversion); CardCatalogGrpcClient does the work through gRPC.
public interface ICardCatalogClient
{
    Task<List<Card>> GetCardsByIdsAsync(List<string> cardIds);
    Task<Format> GetFormatAsync(string name);
    Task<List<FormatDto>> GetFormatsAsync();
    Task<FormatDto> GetFormatDetailsAsync(string id);
    Task<FormatDto> CreateFormatAsync(SaveFormatDto request);
    Task<FormatDto> UpdateFormatAsync(string id, SaveFormatDto request);
}
