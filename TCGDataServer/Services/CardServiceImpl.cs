
using Grpc.Core;
using TCG.Grpc;
using TCG.Shared.Model;

namespace TCGDataServer.Services;

public class CardServiceImpl : CardService.CardServiceBase
{
    // PoC card data based on the team's JSON catalogue.
    // Regulation marks are temporary test values.

    private static readonly Dictionary<string, Card> Cards = new()
    {
        ["me5-48"] = new Card
        {
            Id = "me5-48",
            Name = "Mega Darkrai ex",
            Supertype = "Pokémon",
            Subtypes = ["Basic", "MEGA", "ex"],
            RegulationMark = "I",
            Series = "Mega Evolution",
            SetName = "Pitch Black",
            SetCode = "PBL",
            SetId = "me5",
            ReleaseDate = new DateOnly(2026, 7, 17),
            Number = "48",
            CardCode = "PBL 48",
            Rarity = "Double Rare"
        },

        ["me5-101"] = new Card
        {
            Id = "me5-101",
            Name = "Mega Darkrai ex",
            Supertype = "Pokémon",
            Subtypes = ["Basic", "MEGA", "ex"],
            RegulationMark = "I",
            Series = "Mega Evolution",
            SetName = "Pitch Black",
            SetCode = "PBL",
            SetId = "me5",
            ReleaseDate = new DateOnly(2026, 7, 17),
            Number = "101",
            CardCode = "PBL 101",
            Rarity = "Ultra Rare"
        },

        ["sve-7"] = new Card
        {
            Id = "sve-7",
            Name = "Basic Darkness Energy",
            Supertype = "Energy",
            Subtypes = ["Basic"],
            RegulationMark = null,
            Series = "Scarlet & Violet",
            SetName = "Scarlet & Violet Energies",
            SetCode = "SVE",
            SetId = "sve",
            ReleaseDate = new DateOnly(2023, 3, 31),
            Number = "7",
            CardCode = "SVE 7",
            Rarity = "Common"
        },

        ["sv5-153"] = new Card
        {
            Id = "sv5-153",
            Name = "Master Ball",
            Supertype = "Trainer",
            Subtypes = ["Item", "ACE SPEC"],
            RegulationMark = "H",
            Series = "Scarlet & Violet",
            SetName = "Temporal Forces",
            SetCode = "TEF",
            SetId = "sv5",
            ReleaseDate = new DateOnly(2024, 3, 22),
            Number = "153",
            CardCode = "TEF 153",
            Rarity = "ACE SPEC Rare"
        },

        ["sv8pt5-116"] = new Card
        {
            Id = "sv8pt5-116",
            Name = "Max Rod",
            Supertype = "Trainer",
            Subtypes = ["Item", "ACE SPEC"],
            RegulationMark = "H",
            Series = "Scarlet & Violet",
            SetName = "Prismatic Evolutions",
            SetCode = "PRE",
            SetId = "sv8pt5",
            ReleaseDate = new DateOnly(2025, 1, 17),
            Number = "116",
            CardCode = "PRE 116",
            Rarity = "ACE SPEC Rare"
        },

        ["sv1-166"] = new Card
        {
            Id = "sv1-166",
            Name = "Arven",
            Supertype = "Trainer",
            Subtypes = ["Supporter"],
            RegulationMark = "G",
            Series = "Scarlet & Violet",
            SetName = "Scarlet & Violet",
            SetCode = "SVI",
            SetId = "sv1",
            ReleaseDate = new DateOnly(2023, 3, 31),
            Number = "166",
            CardCode = "SVI 166",
            Rarity = "Uncommon"
        }
    };

    public override Task<GetCardsByIdsResponse> GetCardsByIds(
        GetCardsByIdsRequest request,
        ServerCallContext context)
    {
        var response = new GetCardsByIdsResponse();

        foreach (var id in request.CardIds.Distinct())
        {
            if (!Cards.TryGetValue(id, out var card))
            {
                continue;
            }

            var cardResponse = new CardResponse
            {
                Id = card.Id,
                Name = card.Name,
                Supertype = card.Supertype,
                RegulationMark = card.RegulationMark ?? "",
                Series = card.Series,
                SetName = card.SetName,
                SetCode = card.SetCode,
                SetId = card.SetId,
                ReleaseDate = card.ReleaseDate.ToString("yyyy-MM-dd"),
                Number = card.Number,
                CardCode = card.CardCode,
                Rarity = card.Rarity
            };

            cardResponse.Subtypes.Add(card.Subtypes);

            response.Cards.Add(cardResponse);
        }

        return Task.FromResult(response);
    }

    public override Task<FormatResponse> GetFormat(
        GetFormatRequest request,
        ServerCallContext context)
    {
        if (!string.Equals(
                request.Name,
                "Standard",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new RpcException(
                new Status(
                    StatusCode.NotFound,
                    "Format not found"));
        }

        var format = new Format
        {
            Name = "Standard",
            AllowedRegulationMarks = ["H", "I"]
        };

        var response = new FormatResponse
        {
            Name = format.Name
        };

        response.AllowedRegulationMarks.Add(
            format.AllowedRegulationMarks);

        return Task.FromResult(response);
    }
}
