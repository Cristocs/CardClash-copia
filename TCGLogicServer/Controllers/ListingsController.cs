using Microsoft.AspNetCore.Mvc;
using TCG.Shared.Dtos;
using TCGLogicServer.Services;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Controllers;

// Trade listings (S1-13). gRPC errors from T3 are turned into HTTP errors by GrpcExceptionFilter.
[ApiController]
[Route("api")]
public class ListingsController : ControllerBase
{
    private readonly TradeGrpcClient _tradeClient;

    public ListingsController(TradeGrpcClient tradeClient)
    {
        _tradeClient = tradeClient;
    }

    // GET /api/listings                          -> all open listings
    // GET /api/listings?cardId=me5-48&type=HAVE  -> filtered
    [HttpGet("listings")]
    public async Task<ActionResult<List<TradeListingDto>>> GetOpenListings(string? cardId, string? type)
    {
        var error = TradeListingRules.CheckTypeFilter(type);
        if (error is not null)
            return BadRequest(error);

        var card = string.IsNullOrWhiteSpace(cardId) ? null : cardId.Trim();
        return Ok(await _tradeClient.GetOpenListingsAsync(card, type));
    }

    // GET /api/users/2/listings   -> open and closed listings of user 2
    [HttpGet("users/{userId:long}/listings")]
    public async Task<ActionResult<List<TradeListingDto>>> GetListingsByUser(long userId)
    {
        if (userId <= 0)
            return BadRequest("Invalid user id");

        return Ok(await _tradeClient.GetListingsByUserAsync(userId));
    }

    // POST /api/listings   body: { "userId": 2, "cardId": "me5-48", "quantity": 1, "value": 12.50, "type": "HAVE" }
    [HttpPost("listings")]
    public async Task<ActionResult<TradeListingDto>> CreateListing(CreateListingDto request)
    {
        var error = TradeListingRules.CheckCreate(request);
        if (error is not null)
            return BadRequest(error);

        var created = await _tradeClient.CreateListingAsync(request);
        return StatusCode(201, created);
    }

    // PUT /api/listings/1/close   body: { "userId": 2 }
    [HttpPut("listings/{id:long}/close")]
    public async Task<ActionResult<TradeListingDto>> CloseListing(long id, CloseListingDto request)
    {
        if (id <= 0 || request.UserId <= 0)
            return BadRequest("Invalid listing or user id");

        // 1. Is it one of this user's listings?
        var mine = (await _tradeClient.GetListingsByUserAsync(request.UserId))
            .FirstOrDefault(l => l.Id == id);

        if (mine is null)
        {
            // 2. Not theirs: does it exist as someone else's open listing?
            var other = (await _tradeClient.GetOpenListingsAsync(null, null))
                .FirstOrDefault(l => l.Id == id);

            if (other is null)
                return NotFound($"Listing {id} not found");

            return StatusCode(403, TradeListingRules.CheckOwner(other, request.UserId));
        }

        // 3. It is theirs: it must still be open
        var error = TradeListingRules.CheckCanClose(mine);
        if (error is not null)
            return Conflict(error);

        return Ok(await _tradeClient.CloseListingAsync(id));
    }
}