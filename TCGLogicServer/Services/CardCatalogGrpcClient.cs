using System.Globalization;
using TCG.Grpc;
using TCG.Shared.Model;

namespace TCGLogicServer.Services;

public class CardCatalogGrpcClient
{
    private readonly CardService.CardServiceClient _client;

    // the generated client comes from DI (registered in Program.cs)
    public CardCatalogGrpcClient(CardService.CardServiceClient client)
    {
        _client = client;
    }

    public async Task<List<Card>> GetCardsByIdsAsync(List<string> cardIds)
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

            cards.Add(new Card
            {
                Id = cardResponse.Id,
                Name = cardResponse.Name,
                Supertype = cardResponse.Supertype,
                Subtypes = cardResponse.Subtypes.ToList(),
                RegulationMark = string.IsNullOrEmpty(cardResponse.RegulationMark)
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
            });
        }

        return cards;
    }

    public async Task<Format> GetFormatAsync(string name)
    {
        var response = await _client.GetFormatAsync(new GetFormatRequest { Name = name });

        return new Format
        {
            Name = response.Name,
            AllowedRegulationMarks = response.AllowedRegulationMarks.ToList()
        };
    }
}