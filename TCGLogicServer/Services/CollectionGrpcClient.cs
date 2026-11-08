using Grpc.Net.Client;
using TCG.Grpc;
using TCG.Shared.Dtos;

namespace TCGLogicServer.Services;

// Talks to the Java data server (T3) for collections
public class CollectionGrpcClient : IDisposable
{
    private readonly GrpcChannel _channel;
    private readonly CollectionService.CollectionServiceClient _client;

    public CollectionGrpcClient()
    {
        _channel = GrpcChannel.ForAddress("http://localhost:5203");
        _client = new CollectionService.CollectionServiceClient(_channel);
    }

    public async Task<CollectionDto> GetCollectionAsync(long userId)
    {
        var response = await _client.GetCollectionAsync(new IdRequest { Id = userId });

        // gRPC message -> DTO for Blazor
        return new CollectionDto
        {
            UserId = response.UserId,
            Entries = response.Entries
                .Select(e => new CollectionEntryDto { CardId = e.CardId, Quantity = e.Quantity })
                .ToList()
        };
    }

    public async Task<CollectionEntryDto> SetCollectionEntryAsync(long userId, string cardId, int quantity)
    {
        var response = await _client.SetCollectionEntryAsync(new SetCollectionEntryRequest
        {
            UserId = userId,
            CardId = cardId,
            Quantity = quantity
        });

        return new CollectionEntryDto { CardId = response.CardId, Quantity = response.Quantity };
    }

    public void Dispose() => _channel.Dispose();
}