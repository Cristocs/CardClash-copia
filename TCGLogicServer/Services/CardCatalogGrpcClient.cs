using System.Globalization;
using TCG.Grpc;
using TCG.Shared.Dtos;
using TCG.Shared.Model;

namespace TCGLogicServer.Services;

public class CardCatalogGrpcClient : ICardCatalogClient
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

    // ── R-39 Formats (UC3) ──

    public async Task<List<FormatDto>> GetFormatsAsync()
    {
        var response = await _client.ListFormatsAsync(new Empty());
        return response.Formats.Select(ToFormatDto).ToList();
    }

    // the format with all its deck rules; a missing format gives NotFound from T3
    public async Task<FormatDto> GetFormatDetailsAsync(string id)
    {
        var response = await _client.GetFormatAsync(new GetFormatRequest { Name = id });
        return ToFormatDto(response);
    }

    // T3 answers AlreadyExists if the id is taken (UC3 4a)
    public async Task<FormatDto> CreateFormatAsync(SaveFormatDto request)
    {
        var response = await _client.CreateFormatAsync(ToFormatRequest(request.Id, request));
        return ToFormatDto(response);
    }

    public async Task<FormatDto> UpdateFormatAsync(string id, SaveFormatDto request)
    {
        var response = await _client.UpdateFormatAsync(ToFormatRequest(id, request));
        return ToFormatDto(response);
    }

    private static FormatRequest ToFormatRequest(string id, SaveFormatDto request)
    {
        var grpcRequest = new FormatRequest
        {
            Id = id.Trim().ToLowerInvariant(),     // the DB id is "standard"
            DeckSize = request.DeckSize,
            MaxCopies = request.MaxCopies,
            MaxAceSpec = request.MaxAceSpec
        };
        grpcRequest.LegalMarks.Add(request.LegalMarks.Select(m => m.Trim().ToUpperInvariant()));
        return grpcRequest;
    }

    private static FormatDto ToFormatDto(FormatResponse f) => new()
    {
        Id = f.Name,
        DeckSize = f.DeckSize,
        MaxCopies = f.MaxCopies,
        MaxAceSpec = f.MaxAceSpec,
        LegalMarks = f.AllowedRegulationMarks.ToList()
    };
}
