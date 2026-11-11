using Microsoft.AspNetCore.Mvc;
using TCG.Shared.Dtos;
using TCGLogicServer.Services;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Controllers;

// Trade listings (UC13, UC14). gRPC errors from T3 are turned into HTTP errors by GrpcExceptionFilter.
[ApiController]
[Route("api")]
public class ListingsController : ControllerBase
{
    private readonly TradeGrpcClient _tradeClient;

    public ListingsController(TradeGrpcClient tradeClient)
    {
        _tradeClient = tradeClient;
    }

    // GET /api/listings                 -> all open listings
    // GET /api/listings?cardId=me5-48   -> only that card
    [HttpGet("listings")]
    public async Task<ActionResult<List<TradeListingDto>>> GetOpenListings(string? cardId)
    {
        var card = string.IsNullOrWhiteSpace(cardId) ? null : cardId.Trim();
        return Ok(await _tradeClient.GetOpenListingsAsync(card));
    }

    // GET /api/users/2/listings   -> open and closed listings of user 2
    [HttpGet("users/{userId:long}/listings")]
    public async Task<ActionResult<List<TradeListingDto>>> GetListingsByUser(long userId)
    {
        if (userId <= 0)
            return BadRequest("Invalid user id");

        return Ok(await _tradeClient.GetListingsByUserAsync(userId));
    }

    // POST /api/listings   body: { "userId": 2, "cardId": "me5-48", "quantity": 1 }
    [HttpPost("listings")]
    public async Task<ActionResult<TradeListingDto>> CreateListing(CreateListingDto request)
    {
        var error = TradeListingRules.CheckCreate(request);
        if (error is not null)
            return BadRequest(error);

        var created = await _tradeClient.CreateListingAsync(request);
        return StatusCode(201, created);
    }

    // PUT /api/listings/1   body: { "userId": 2, "cardId": "me5-101", "quantity": 2 }   (UC14)
    [HttpPut("listings/{id:long}")]
    public async Task<ActionResult<TradeListingDto>> UpdateListing(long id, UpdateListingDto request)
    {
        if (id <= 0)
            return BadRequest("Invalid listing id");

        var error = TradeListingRules.CheckUpdate(request);
        if (error is not null)
            return BadRequest(error);

        var (_, problem) = await FindOwnOpenListingAsync(id, request.UserId);
        if (problem is not null)
            return problem;

        return Ok(await _tradeClient.UpdateListingAsync(id, request));
    }

    // PUT /api/listings/1/close   body: { "userId": 2 }
    [HttpPut("listings/{id:long}/close")]
    public async Task<ActionResult<TradeListingDto>> CloseListing(long id, CloseListingDto request)
    {
        if (id <= 0 || request.UserId <= 0)
            return BadRequest("Invalid listing or user id");

        var (_, problem) = await FindOwnOpenListingAsync(id, request.UserId);
        if (problem is not null)
            return problem;

        return Ok(await _tradeClient.CloseListingAsync(id));
    }

    // The checks shared by editing and closing:
    // 404 if the listing does not exist, 403 if it is someone else's, 409 if it is closed.
    // Returns the listing, or the error to send back.
    private async Task<(TradeListingDto? Listing, ActionResult? Problem)> FindOwnOpenListingAsync(long id, long userId)
    {
        // 1. Is it one of this user's listings?
        var mine = (await _tradeClient.GetListingsByUserAsync(userId))
            .FirstOrDefault(l => l.Id == id);

        if (mine is null)
        {
            // 2. Not theirs: does it exist as someone else's open listing?
            var other = (await _tradeClient.GetOpenListingsAsync(null))
                .FirstOrDefault(l => l.Id == id);

            if (other is null)
                return (null, NotFound($"Listing {id} not found"));

            return (null, StatusCode(403, TradeListingRules.CheckOwner(other, userId)));
        }

        // 3. It is theirs: it must still be open
        var error = TradeListingRules.CheckIsOpen(mine);
        if (error is not null)
            return (null, Conflict(error));

        return (mine, null);
    }
}