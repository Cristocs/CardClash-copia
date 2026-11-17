using Microsoft.AspNetCore.Mvc;
using TCG.Shared.Dtos;
using TCGLogicServer.Services;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Controllers;

// ── R-38 Matchmaking endpoints (UC11 Set availability, UC12 Find casual opponent) ──
// gRPC errors from T3 are turned into HTTP errors by GrpcExceptionFilter.
[ApiController]
[Route("api")]
public class MatchmakingController : ControllerBase
{
    private readonly MatchmakingGrpcClient _matchmakingClient;

    public MatchmakingController(MatchmakingGrpcClient matchmakingClient)
    {
        _matchmakingClient = matchmakingClient;
    }

    // GET /api/users/2/availability
    [HttpGet("users/{userId:long}/availability")]
    public async Task<ActionResult<List<AvailabilitySlotDto>>> GetAvailability(long userId)
    {
        if (userId <= 0)
            return BadRequest("Invalid user id");

        return Ok(await _matchmakingClient.GetAvailabilityAsync(userId));
    }

    // PUT /api/users/2/availability   body: { "slots": [ { "formatId": "standard", "startTime": "...", "endTime": "..." } ] }
    // Replaces all the slots. Overlapping slots are merged (3a); an empty list removes the user from searches (3c).
    [HttpPut("users/{userId:long}/availability")]
    public async Task<ActionResult<List<AvailabilitySlotDto>>> SetAvailability(long userId, SetAvailabilityDto request)
    {
        if (userId <= 0)
            return BadRequest("Invalid user id");

        var error = MatchmakingRules.CheckSlots(request.Slots);
        if (error is not null)
            return BadRequest(error);

        var merged = MatchmakingRules.MergeSlots(request.Slots);
        return Ok(await _matchmakingClient.SetAvailabilityAsync(userId, merged));
    }

    // GET /api/matchmaking/opponents?userId=2&formatId=standard&start=2026-11-20T18:00:00Z&end=2026-11-20T21:00:00Z
    // An empty list means nobody matches (2a); the page can then suggest a wider search.
    [HttpGet("matchmaking/opponents")]
    public async Task<ActionResult<List<OpponentDto>>> FindOpponents(long userId, string? formatId,
        DateTimeOffset start, DateTimeOffset end)
    {
        var error = MatchmakingRules.CheckSearch(userId, formatId, start, end);
        if (error is not null)
            return BadRequest(error);

        return Ok(await _matchmakingClient.FindOpponentsAsync(userId, formatId!, start, end));
    }

    // POST /api/match-requests   body: { "requesterId": 4, "opponentId": 3, "formatId": "standard", "proposedTime": "..." }
    [HttpPost("match-requests")]
    public async Task<ActionResult<MatchRequestDto>> SendRequest(SendMatchRequestDto request)
    {
        var error = MatchmakingRules.CheckSend(request, DateTimeOffset.UtcNow);
        if (error is not null)
            return BadRequest(error);

        var opponentSlots = await _matchmakingClient.GetAvailabilityAsync(request.OpponentId);
        error = MatchmakingRules.CheckOpponentAvailable(opponentSlots, request);
        if (error is not null)
            return Conflict(error);

        var created = await _matchmakingClient.SendMatchRequestAsync(request);
        return CreatedAtAction(nameof(GetRequest), new { id = created.Id }, created);
    }

    // GET /api/match-requests/2
    [HttpGet("match-requests/{id:long}")]
    public async Task<ActionResult<MatchRequestDto>> GetRequest(long id)
    {
        if (id <= 0)
            return BadRequest("Invalid request id");

        return Ok(await _matchmakingClient.GetMatchRequestAsync(id));
    }

    // GET /api/users/2/match-requests   (sent and received, newest first)
    // Requests nobody answered before their time are cancelled here (4b).
    [HttpGet("users/{userId:long}/match-requests")]
    public async Task<ActionResult<List<MatchRequestDto>>> GetRequestsByUser(long userId)
    {
        if (userId <= 0)
            return BadRequest("Invalid user id");

        var requests = await _matchmakingClient.GetMatchRequestsAsync(userId);
        var now = DateTimeOffset.UtcNow;
        for (var i = 0; i < requests.Count; i++)
        {
            if (MatchmakingRules.IsExpired(requests[i], now))
                requests[i] = await _matchmakingClient.AnswerMatchRequestAsync(requests[i].Id, MatchmakingRules.Cancelled);
        }
        return Ok(requests);
    }

    // PUT /api/match-requests/2/accept   body: { "userId": 2 }
    [HttpPut("match-requests/{id:long}/accept")]
    public Task<ActionResult<MatchRequestDto>> Accept(long id, MatchRequestActionDto request) =>
        AnswerAsync(id, request, MatchmakingRules.Accepted);

    // PUT /api/match-requests/2/decline   body: { "userId": 2 }
    [HttpPut("match-requests/{id:long}/decline")]
    public Task<ActionResult<MatchRequestDto>> Decline(long id, MatchRequestActionDto request) =>
        AnswerAsync(id, request, MatchmakingRules.Declined);

    // PUT /api/match-requests/2/cancel   body: { "userId": 4 }
    [HttpPut("match-requests/{id:long}/cancel")]
    public async Task<ActionResult<MatchRequestDto>> Cancel(long id, MatchRequestActionDto request)
    {
        if (id <= 0 || request.UserId <= 0)
            return BadRequest("Invalid request or user id");

        var matchRequest = await _matchmakingClient.GetMatchRequestAsync(id);

        var error = MatchmakingRules.CheckIsRequester(matchRequest, request.UserId);
        if (error is not null)
            return StatusCode(403, error);

        error = MatchmakingRules.CheckIsPending(matchRequest);
        if (error is not null)
            return Conflict(error);

        return Ok(await _matchmakingClient.AnswerMatchRequestAsync(id, MatchmakingRules.Cancelled));
    }

    // accepting and declining work the same way, only the new status is different
    // 403 if the user is not the opponent, 409 if it was already answered or its time has passed (4b)
    private async Task<ActionResult<MatchRequestDto>> AnswerAsync(long id, MatchRequestActionDto request, string newStatus)
    {
        if (id <= 0 || request.UserId <= 0)
            return BadRequest("Invalid request or user id");

        var matchRequest = await _matchmakingClient.GetMatchRequestAsync(id);

        var error = MatchmakingRules.CheckIsOpponent(matchRequest, request.UserId);
        if (error is not null)
            return StatusCode(403, error);

        error = MatchmakingRules.CheckIsPending(matchRequest);
        if (error is not null)
            return Conflict(error);

        if (MatchmakingRules.IsExpired(matchRequest, DateTimeOffset.UtcNow))
        {
            await _matchmakingClient.AnswerMatchRequestAsync(id, MatchmakingRules.Cancelled);
            return Conflict("The time of this request has passed, so it was cancelled");
        }

        return Ok(await _matchmakingClient.AnswerMatchRequestAsync(id, newStatus));
    }
}
