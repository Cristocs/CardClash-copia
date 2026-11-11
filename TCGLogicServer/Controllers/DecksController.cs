using Grpc.Core;
using Microsoft.AspNetCore.Mvc;
using TCG.Shared.Dtos;
using TCG.Shared.Results;
using TCGLogicServer.Services;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Controllers;

[ApiController]
[Route("api/decks")]
public class DecksController : ControllerBase
{
    private readonly CardCatalogGrpcClient _cardClient;
    private readonly DeckGrpcClient _deckClient;
    private readonly DeckValidator _validator;

    public DecksController(CardCatalogGrpcClient cardClient, DeckGrpcClient deckClient, DeckValidator validator)
    {
        _cardClient = cardClient;
        _deckClient = deckClient;
        _validator = validator;
    }

    // POST /api/decks   body: { "ownerId": 2, "name": "...", "formatId": "standard", "cards": [ { "cardId": "me5-48", "quantity": 4 } ] }
    [HttpPost]
    public async Task<ActionResult<DeckDto>> CreateDeck(CreateDeckDto request)
    {
        var error = DeckRules.CheckCreate(request);
        if (error is not null)
            return BadRequest(error);

        // if the owner, format or a card does not exist, T3 answers NotFound and GrpcExceptionFilter makes it a 404
        var created = await _deckClient.CreateDeckAsync(request);
        return CreatedAtAction(nameof(GetDeck), new { id = created.Id }, created);
    }

    // GET /api/decks/7
    [HttpGet("{id:long}")]
    public async Task<ActionResult<DeckDto>> GetDeck(long id)
    {
        if (id <= 0)
            return BadRequest("Invalid deck id");

        return Ok(await _deckClient.GetDeckAsync(id));
    }

    // GET /api/users/2/decks
    // the leading "/" makes this route ignore the "api/decks" prefix above
    [HttpGet("/api/users/{userId:long}/decks")]
    public async Task<ActionResult<List<DeckDto>>> GetDecksByOwner(long userId)
    {
        if (userId <= 0)
            return BadRequest("Invalid user id");

        return Ok(await _deckClient.GetDecksByOwnerAsync(userId));
    }

    // POST /api/decks/validate
    [HttpPost("validate")]
    public async Task<ActionResult<DeckValidationResult>> Validate(ValidateDeckRequest request)
    {
        // a broken request gives 400
        if (string.IsNullOrWhiteSpace(request.Format))
            return BadRequest("Format is required");

        if (request.Cards.Count == 0)
            return BadRequest("Deck is empty");

        if (request.Cards.Any(c => string.IsNullOrWhiteSpace(c.CardId)))
            return BadRequest("Every card needs a cardId");

        try
        {
            // ask T3 for the cards and the format
            var cardIds = request.Cards.Select(c => c.CardId).Distinct().ToList();
            var cards = await _cardClient.GetCardsByIdsAsync(cardIds);
            var format = await _cardClient.GetFormatAsync(request.Format);

            // an illegal deck still returns 200, with the violations in the result
            var result = _validator.Validate(request.Cards, cards, format);
            return Ok(result);
        }
        catch (RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound)
        {
            // an unknown format is the user's mistake, so 400 and not 404
            return BadRequest($"Unknown format {request.Format}");
        }
        // any other gRPC error is handled by GrpcExceptionFilter
    }
}