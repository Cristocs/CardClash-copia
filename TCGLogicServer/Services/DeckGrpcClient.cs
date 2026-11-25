using System.Globalization;
using TCG.Grpc;
using TCG.Shared.Dtos;
using TCG.Shared.Model;

namespace TCGLogicServer.Services;

// Talks to the Java data server (T3) for decks
public class DeckGrpcClient : IDeckClient
{
    private readonly DeckService.DeckServiceClient _client;

    public DeckGrpcClient(DeckService.DeckServiceClient client)
    {
        _client = client;
    }

    public async Task<DeckDto> CreateDeckAsync(CreateDeckDto request)
    {
        var grpcRequest = new CreateDeckRequest
        {
            OwnerId = request.OwnerId,
            Name = request.Name.Trim(),
            FormatId = request.FormatId.Trim().ToLowerInvariant()   // the DB id is "standard"
        };
        grpcRequest.Entries.AddRange(request.Cards.Select(c => new DeckEntryMessage
        {
            CardId = c.CardId.Trim(),
            Quantity = c.Quantity
        }));

        var response = await _client.CreateDeckAsync(grpcRequest);
        return ToDto(response);
    }

    public async Task<DeckDto> GetDeckAsync(long deckId)
    {
        var response = await _client.GetDeckAsync(new IdRequest { Id = deckId });
        return ToDto(response);
    }

    public async Task<List<DeckDto>> GetDecksByOwnerAsync(long ownerId)
    {
        var response = await _client.ListDecksByOwnerAsync(new IdRequest { Id = ownerId });
        return response.Decks.Select(ToDto).ToList();
    }

    // turns the gRPC message into a DTO for Blazor
    private static DeckDto ToDto(DeckResponse d) => new()
    {
        Id = d.Id,
        OwnerId = d.OwnerId,
        Name = d.Name,
        FormatId = d.FormatId,
        Cards = d.Entries
            .Select(e => new DeckEntries { CardId = e.CardId, Quantity = e.Quantity })
            .ToList(),
        CreatedAt = DateTimeOffset.Parse(d.CreatedAt, CultureInfo.InvariantCulture)
    };
}