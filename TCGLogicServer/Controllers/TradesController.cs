using Microsoft.AspNetCore.Mvc;
using TCG.Shared.Dtos;
using TCGLogicServer.Services;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Controllers;

// trading a card ,make an offer on a listing, accept or decline it, cancel it,
// and both users confirm the swap. gRPC errors from t3
// are turned into HTTP errors by GrpcExceptionFilter.
[ApiController]
[Route("api")]
public class TradesController : ControllerBase
{
    private readonly TradeGrpcClient _tradeClient;

    public TradesController(TradeGrpcClient tradeClient)
    {
        _tradeClient = tradeClient;
    }
    
    [HttpPost("listings/{listingId:long}/offers")]
    public async Task<ActionResult<TradeDto>> MakeOffer(long listingId, MakeOfferDto offer)
    {
        if (listingId <= 0)
            return BadRequest("Invalid listing id");

        var error = TradeRules.CheckOffer(offer);
        if (error is not null)
            return BadRequest(error);

        var listing = await _tradeClient.FindOpenListingAsync(listingId);
        if (listing is null)
            return NotFound($"Listing {listingId} doesn't exist or is already closed");

        error = TradeRules.CheckNotOwnListing(listing, offer.OffererId);
        if (error is not null)
            return StatusCode(403, error);

        var created = await _tradeClient.MakeOfferAsync(listing, offer);
        return CreatedAtAction(nameof(GetTrade), new { id = created.Id }, created);
    }
    
    [HttpGet("trades/{id:long}")]
    public async Task<ActionResult<TradeDto>> GetTrade(long id)
    {
        if (id <= 0)
            return BadRequest("Invalid trade id");

        return Ok(await _tradeClient.GetTradeAsync(id));
    }
    
    [HttpGet("users/{userId:long}/trades")]
    public async Task<ActionResult<List<TradeDto>>> GetTradesByUser(long userId)
    {
        if (userId <= 0)
            return BadRequest("Invalid user id");

        return Ok(await _tradeClient.GetTradesByUserAsync(userId));
    }
    
    [HttpPut("trades/{id:long}/accept")]
    public Task<ActionResult<TradeDto>> Accept(long id, TradeActionDto request) =>
        AnswerAsync(id, request, TradeRules.Accepted);
    
    [HttpPut("trades/{id:long}/decline")]
    public Task<ActionResult<TradeDto>> Decline(long id, TradeActionDto request) =>
        AnswerAsync(id, request, TradeRules.Declined);
    
    [HttpPut("trades/{id:long}/cancel")]
    public async Task<ActionResult<TradeDto>> Cancel(long id, TradeActionDto request)
    {
        if (id <= 0 || request.UserId <= 0)
            return BadRequest("Invalid trade or user id");

        var trade = await _tradeClient.GetTradeAsync(id);

        var error = TradeRules.CheckIsParticipant(trade, request.UserId);
        if (error is not null)
            return StatusCode(403, error);

        error = TradeRules.CheckCanCancel(trade);
        if (error is not null)
            return Conflict(error);

        return Ok(await _tradeClient.UpdateTradeStatusAsync(id, TradeRules.Cancelled));
    }
    
    // each user confirms once after swapping the cards. The second confirm completes the trade.
    [HttpPut("trades/{id:long}/confirm")]
    public async Task<ActionResult<TradeDto>> Confirm(long id, TradeActionDto request)
    {
        if (id <= 0 || request.UserId <= 0)
            return BadRequest("Invalid trade or user id");

        var trade = await _tradeClient.GetTradeAsync(id);

        var error = TradeRules.CheckIsParticipant(trade, request.UserId);
        if (error is not null)
            return StatusCode(403, error);

        error = TradeRules.CheckCanConfirm(trade, request.UserId);
        if (error is not null)
            return Conflict(error);

        return Ok(await _tradeClient.ConfirmTradeAsync(id, request.UserId));
    }

    // accepting and declining work the same way, only the new status is different
    // 403 if the user doesn't own the listing, 409 if the offer was already answered
    // when an offer is accepted, T3 declines the other open offers on the same listing
    private async Task<ActionResult<TradeDto>> AnswerAsync(long id, TradeActionDto request, string newStatus)
    {
        if (id <= 0 || request.UserId <= 0)
            return BadRequest("Invalid trade or user id");

        var trade = await _tradeClient.GetTradeAsync(id);

        var error = TradeRules.CheckIsReceiver(trade, request.UserId);
        if (error is not null)
            return StatusCode(403, error);

        error = TradeRules.CheckCanAnswer(trade);
        if (error is not null)
            return Conflict(error);

        return Ok(await _tradeClient.UpdateTradeStatusAsync(id, newStatus));
    }
}