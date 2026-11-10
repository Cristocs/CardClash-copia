using Microsoft.AspNetCore.Mvc;
using TCG.Shared.Dtos;
using TCGLogicServer.Services;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Controllers;

[ApiController]
[Route("api/tournaments")]
public class TournamentsController : ControllerBase
{
    private readonly TournamentGrpcClient _tournamentClient;

    public TournamentsController(TournamentGrpcClient tournamentClient)
    {
        _tournamentClient = tournamentClient;
    }

    // GET /api/tournaments              -> all tournaments
    // GET /api/tournaments?status=RUNNING -> only running ones
    [HttpGet]
    public async Task<ActionResult<List<TournamentDto>>> GetTournaments(string? status)
    {
        if (status is not null && status != TournamentRules.Registration
                               && status != TournamentRules.Running
                               && status != TournamentRules.Finished)
            return BadRequest("Status must be REGISTRATION, RUNNING or FINISHED");

        // gRPC errors from T3 are turned into HTTP errors by GrpcExceptionFilter
        return Ok(await _tournamentClient.GetTournamentsAsync(status));
    }

    // GET /api/tournaments/3
    [HttpGet("{id:long}")]
    public async Task<ActionResult<TournamentDto>> GetTournament(long id)
    {
        if (id <= 0)
            return BadRequest("Invalid tournament id");

        return Ok(await _tournamentClient.GetTournamentAsync(id));
    }

    // POST /api/tournaments   body: { "name": "...", "organizerId": 1, "formatId": "standard", "startTime": "...", "maxPlayers": 8 }
    [HttpPost]
    public async Task<ActionResult<TournamentDto>> CreateTournament(CreateTournamentDto request)
    {
        var error = TournamentRules.CheckCreate(request, DateTimeOffset.UtcNow);
        if (error is not null)
            return BadRequest(error);

        var created = await _tournamentClient.CreateTournamentAsync(request);
        return CreatedAtAction(nameof(GetTournament), new { id = created.Id }, created);
    }

    // PUT /api/tournaments/3/status   body: { "status": "RUNNING" }  or  { "status": "FINISHED", "winnerId": 2 }
    [HttpPut("{id:long}/status")]
    public async Task<ActionResult<TournamentDto>> UpdateStatus(long id, UpdateTournamentStatusDto request)
    {
        if (id <= 0)
            return BadRequest("Invalid tournament id");

        // read the current status first, so the rules can check the change (404 if it does not exist)
        var current = await _tournamentClient.GetTournamentAsync(id);

        var error = TournamentRules.CheckStatusChange(current.Status, request);
        if (error is not null)
            return Conflict(error);

        return Ok(await _tournamentClient.UpdateStatusAsync(id, request));
    }
}
