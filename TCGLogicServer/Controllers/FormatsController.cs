using Microsoft.AspNetCore.Mvc;
using TCG.Shared.Dtos;
using TCGLogicServer.Services;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Controllers;

// ── R-39 Formats endpoints (UC3 Manage formats) ──
// Everyone can read the formats; only admins create or change them.
[ApiController]
[Route("api/formats")]
public class FormatsController : ControllerBase
{
    private readonly CardCatalogGrpcClient _cardClient;
    private readonly TournamentGrpcClient _tournamentClient;
    private readonly UserGrpcClient _userClient;

    public FormatsController(CardCatalogGrpcClient cardClient, TournamentGrpcClient tournamentClient,
        UserGrpcClient userClient)
    {
        _cardClient = cardClient;
        _tournamentClient = tournamentClient;
        _userClient = userClient;
    }

    // GET /api/formats
    [HttpGet]
    public async Task<ActionResult<List<FormatDto>>> GetFormats()
    {
        return Ok(await _cardClient.GetFormatsAsync());
    }

    // GET /api/formats/standard
    [HttpGet("{id}")]
    public async Task<ActionResult<FormatDto>> GetFormat(string id)
    {
        return Ok(await _cardClient.GetFormatDetailsAsync(id));
    }

    // POST /api/formats   body: { "userId": 1, "id": "expanded", "deckSize": 60, "maxCopies": 4, "maxAceSpec": 1, "legalMarks": ["F", "G", "H"] }
    // A name that is taken gives 409 (4a)
    [HttpPost]
    public async Task<ActionResult<FormatDto>> CreateFormat(SaveFormatDto request)
    {
        var error = FormatRules.CheckFormat(request);
        if (error is not null)
            return BadRequest(error);

        error = await CheckAdminAsync(request.UserId);
        if (error is not null)
            return StatusCode(403, error);

        var created = await _cardClient.CreateFormatAsync(request);
        return CreatedAtAction(nameof(GetFormat), new { id = created.Id }, created);
    }

    // PUT /api/formats/standard   body: { "userId": 1, "deckSize": 60, "maxCopies": 4, "maxAceSpec": 1, "legalMarks": ["H", "I", "J"] }
    // Refused while a running tournament uses the format (2a)
    [HttpPut("{id}")]
    public async Task<ActionResult<FormatDto>> UpdateFormat(string id, SaveFormatDto request)
    {
        request.Id = id;
        var error = FormatRules.CheckFormat(request);
        if (error is not null)
            return BadRequest(error);

        error = await CheckAdminAsync(request.UserId);
        if (error is not null)
            return StatusCode(403, error);

        var running = await _tournamentClient.GetTournamentsAsync(TournamentRules.Running);
        error = FormatRules.CheckNotInUse(id, running);
        if (error is not null)
            return Conflict(error);

        return Ok(await _cardClient.UpdateFormatAsync(id, request));
    }

    // a missing user gives 404 through GrpcExceptionFilter
    private async Task<string?> CheckAdminAsync(long userId)
    {
        if (userId <= 0)
            return "Log in as an admin to manage formats";

        return UserRules.CheckIsAdmin(await _userClient.GetUserAsync(userId));
    }
}
