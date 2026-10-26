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
    private readonly DeckValidator _validator;

    public DecksController(CardCatalogGrpcClient cardClient, DeckValidator validator)
    {
        _cardClient = cardClient;
        _validator = validator;
    }

    [HttpPost("validate")]
    public async Task<ActionResult<DeckValidationResult>> Validate(ValidateDeckRequest request)
    {
        // broken request -> 400
        if(string.IsNullOrWhiteSpace(request.Format))
            return BadRequest("Format is required");
        
        if(request.Cards.Count == 0 )
            return BadRequest("Deck is empty");

        if (request.Cards.Any(c => string.IsNullOrWhiteSpace(c.CardId)))
            return BadRequest("Every card needs a cardId");

        try
        {
            // ask T3 for data 
            var cardIds = request.Cards.Select(c => c.CardId).Distinct().ToList();
            var cards = await _cardClient.GetCardsByIdsAsync(cardIds);
            var format = await _cardClient.GetFormatAsync(request.Format);

            // validate, illegal deck returns 200

            var result = _validator.Validate(request.Cards, cards, format);
            return Ok(result);
        }
        catch (RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound)
        {
            return BadRequest($"Unknown format {request.Format}");
        }
        catch (RpcException)
        {
            return StatusCode(503, "The card service is not available");
        }

    }
}