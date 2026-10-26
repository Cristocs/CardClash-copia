
using System.Globalization;
using Grpc.Net.Client;
using TCG.Grpc;
using TCG.Shared.Model;

namespace TCGLogicServer.Services;

public class CardCatalogGrpcClient : IDisposable
{
    private readonly GrpcChannel _channel;
    private readonly CardService.CardServiceClient _client;

    public CardCatalogGrpcClient()
    {
        _channel = GrpcChannel.ForAddress("http://localhost:5203");
        _client = new CardService.CardServiceClient(_channel);
    }

    public async Task<List<Card>> GetCardsByIdsAsync(
        List<string> cardIds)
    {
        var request = new GetCardsByIdsRequest();

        request.CardIds.Add(cardIds.Distinct());

        var response = await _client.GetCardsByIdsAsync(request);

        var cards = new List<Card>();

        foreach (var cardResponse in response.Cards)
        {
            DateOnly.TryParseExact(
                cardResponse.ReleaseDate,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var releaseDate);

            var card = new Card
            {
                Id = cardResponse.Id,
                Name = cardResponse.Name,
                Supertype = cardResponse.Supertype,
                Subtypes = cardResponse.Subtypes.ToList(),
                RegulationMark =
                    string.IsNullOrEmpty(cardResponse.RegulationMark)
                        ? null
                        : cardResponse.RegulationMark,
                Series = cardResponse.Series,
                SetName = cardResponse.SetName,
                SetCode = cardResponse.SetCode,
                SetId = cardResponse.SetId,
                ReleaseDate = releaseDate,
                Number = cardResponse.Number,
                CardCode = cardResponse.CardCode,
                Rarity = cardResponse.Rarity
            };

            cards.Add(card);
        }

        return cards;
    }

    public async Task<Format> GetFormatAsync(string name)
    {
        var request = new GetFormatRequest
        {
            Name = name
        };

        var response = await _client.GetFormatAsync(request);

        return new Format
        {
            Name = response.Name,
            AllowedRegulationMarks =
                response.AllowedRegulationMarks.ToList()
        };
    }

    public void Dispose()
    {
        _channel.Dispose();
    }
}
