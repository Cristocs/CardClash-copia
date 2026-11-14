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
    private readonly DeckGrpcClient _deckClient;
    private readonly CardCatalogGrpcClient _cardClient;
    private readonly DeckValidator _validator;

    public TournamentsController(TournamentGrpcClient tournamentClient, DeckGrpcClient deckClient,
        CardCatalogGrpcClient cardClient, DeckValidator validator)
    {
        _tournamentClient = tournamentClient;
        _deckClient = deckClient;
        _cardClient = cardClient;
        _validator = validator;
    }

    // GET /api/tournaments gives every tournament
    // GET /api/tournaments?status=RUNNING gives only the running ones
    [HttpGet]
    public async Task<ActionResult<List<TournamentDto>>> GetTournaments(string? status)
    {
        if (status is not null && status != TournamentRules.Registration
                               && status != TournamentRules.Running
                               && status != TournamentRules.Finished)
            return BadRequest("Status must be REGISTRATION, RUNNING or FINISHED");

        // if T3 fails, GrpcExceptionFilter turns the gRPC error into an HTTP error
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

        // read the current status first so the rules can check the change; a missing tournament gives 404
        var current = await _tournamentClient.GetTournamentAsync(id);

        var error = TournamentRules.CheckStatusChange(current.Status, request);
        if (error is not null)
            return Conflict(error);

        return Ok(await _tournamentClient.UpdateStatusAsync(id, request));
    }

    // ── S1-11 Registration ──

    // GET /api/tournaments/1/registrations
    [HttpGet("{id:long}/registrations")]
    public async Task<ActionResult<List<RegistrationDto>>> GetRegistrations(long id)
    {
        if (id <= 0)
            return BadRequest("Invalid tournament id");

        return Ok(await _tournamentClient.GetRegistrationsAsync(id));
    }

    // POST /api/tournaments/1/registrations   body: { "userId": 6, "deckId": 5 }
    [HttpPost("{id:long}/registrations")]
    public async Task<ActionResult<RegistrationDto>> Register(long id, RegisterPlayerDto request)
    {
        if (id <= 0 || request.UserId <= 0 || request.DeckId <= 0)
            return BadRequest("Tournament, user and deck ids must be positive");

        // if the tournament or the deck does not exist, the filter answers with a 404
        var tournament = await _tournamentClient.GetTournamentAsync(id);
        var registrations = await _tournamentClient.GetRegistrationsAsync(id);

        // closed, full or already signed up is a conflict with the tournament's state
        var error = RegistrationRules.CheckOpen(tournament, registrations, request.UserId);
        if (error is not null)
            return Conflict(error);

        var deck = await _deckClient.GetDeckAsync(request.DeckId);

        // the deck has to be the user's own and made for this tournament's format
        error = RegistrationRules.CheckDeck(deck, request.UserId, tournament);
        if (error is not null)
            return BadRequest(error);

        // registering always checks the deck against the format rules (UC5 includes UC6)
        var cardIds = deck.Cards.Select(c => c.CardId).Distinct().ToList();
        var cards = await _cardClient.GetCardsByIdsAsync(cardIds);
        var format = await _cardClient.GetFormatAsync(tournament.FormatId);

        var validation = _validator.Validate(deck.Cards, cards, format);
        if (!validation.IsValid)
            return BadRequest(validation);   // sends back every problem so the page can show them

        var created = await _tournamentClient.RegisterPlayerAsync(id, request);
        return CreatedAtAction(nameof(GetRegistrations), new { id }, created);
    }

    // ── R-35 Withdraw (UC7) ──

    // POST /api/tournaments/1/withdraw   body: { "userId": 4 }
    // Before the start the spot is freed; after the start the results so far stay
    // and the player is not paired again (the Swiss pairing skips withdrawn players).
    [HttpPost("{id:long}/withdraw")]
    public async Task<ActionResult<RegistrationDto>> Withdraw(long id, WithdrawPlayerDto request)
    {
        if (id <= 0 || request.UserId <= 0)
            return BadRequest("Tournament and user ids must be positive");

        // a missing tournament gives 404 through the filter
        var tournament = await _tournamentClient.GetTournamentAsync(id);
        var registrations = await _tournamentClient.GetRegistrationsAsync(id);

        var error = RegistrationRules.CheckWithdraw(tournament, registrations, request.UserId);
        if (error is not null)
            return error.Contains("not registered") ? NotFound(error) : Conflict(error);

        return Ok(await _tournamentClient.WithdrawPlayerAsync(id, request.UserId));
    }
}
