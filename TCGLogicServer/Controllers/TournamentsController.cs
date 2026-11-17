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
    private readonly UserGrpcClient _userClient;

    public TournamentsController(TournamentGrpcClient tournamentClient, DeckGrpcClient deckClient,
        CardCatalogGrpcClient cardClient, DeckValidator validator, UserGrpcClient userClient)
    {
        _tournamentClient = tournamentClient;
        _deckClient = deckClient;
        _cardClient = cardClient;
        _validator = validator;
        _userClient = userClient;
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

        // R-34: only admins organize tournaments (UC4). A missing organizer gives 404.
        var organizer = await _userClient.GetUserAsync(request.OrganizerId);
        error = UserRules.CheckIsAdmin(organizer);
        if (error is not null)
            return StatusCode(403, error);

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

    // ── R-32 Rounds, results and ending a tournament (UC8, UC9, UC10) ──

    // GET /api/tournaments/2/rounds
    [HttpGet("{id:long}/rounds")]
    public async Task<ActionResult<List<RoundDto>>> GetRounds(long id)
    {
        if (id <= 0)
            return BadRequest("Invalid tournament id");

        return Ok(await _tournamentClient.GetRoundsAsync(id));
    }

    // POST /api/tournaments/1/rounds   body: { "userId": 1 }
    // UC8: starts the next round. The first round closes registration and pairs at random (1b);
    // later rounds pair by score without rematches. Refused while a result is missing (1a).
    [HttpPost("{id:long}/rounds")]
    public async Task<ActionResult<RoundDto>> StartRound(long id, TournamentActionDto request)
    {
        if (id <= 0 || request.UserId <= 0)
            return BadRequest("Tournament and user ids must be positive");

        var user = await _userClient.GetUserAsync(request.UserId);
        var error = UserRules.CheckIsAdmin(user);
        if (error is not null)
            return StatusCode(403, error);

        var tournament = await _tournamentClient.GetTournamentAsync(id);
        var registrations = await _tournamentClient.GetRegistrationsAsync(id);
        var rounds = await _tournamentClient.GetRoundsAsync(id);

        error = RoundRules.CheckCanStartRound(tournament, registrations, rounds);
        if (error is not null)
            return Conflict(error);

        if (tournament.Status == TournamentRules.Registration)
            await _tournamentClient.UpdateStatusAsync(id, new UpdateTournamentStatusDto { Status = TournamentRules.Running });

        // the round that just ended is closed before the next one starts
        var last = rounds.MaxBy(r => r.RoundNumber);
        if (last is not null && last.Status != RoundRules.Finished)
            await _tournamentClient.UpdateRoundStatusAsync(last.Id, RoundRules.Finished);

        var standings = SwissRules.Standings(registrations, rounds);
        var pairings = SwissRules.Pair(standings, rounds, Random.Shared);
        var nextNumber = (last?.RoundNumber ?? 0) + 1;

        var created = await _tournamentClient.CreateRoundAsync(id, nextNumber, pairings);
        return CreatedAtAction(nameof(GetRounds), new { id }, created);
    }

    // PUT /api/tournaments/1/matches/4/result   body: { "userId": 2, "player1Wins": 2, "player2Wins": 1 }
    // UC9: a player in the match (or an admin, 1a) enters how many games each player won.
    // Note: the schema has no field for the opponent's confirmation (step 3), so the result counts straight away.
    [HttpPut("{id:long}/matches/{matchId:long}/result")]
    public async Task<ActionResult<MatchDto>> ReportResult(long id, long matchId, MatchResultDto request)
    {
        if (id <= 0 || matchId <= 0)
            return BadRequest("Invalid tournament or match id");

        var error = RoundRules.CheckResult(request);
        if (error is not null)
            return BadRequest(error);

        var rounds = await _tournamentClient.GetRoundsAsync(id);
        var round = rounds.FirstOrDefault(r => r.Matches.Any(m => m.Id == matchId));
        if (round is null)
            return NotFound($"Match {matchId} is not part of tournament {id}");

        var match = round.Matches.First(m => m.Id == matchId);
        var user = await _userClient.GetUserAsync(request.UserId);

        error = RoundRules.CheckCanReport(match, user);
        if (error is not null)
            return StatusCode(403, error);

        error = RoundRules.CheckMatchOpen(match, round);
        if (error is not null)
            return Conflict(error);

        var winner = RoundRules.Winner(match, request);
        return Ok(await _tournamentClient.UpdateMatchResultAsync(matchId, request.Player1Wins, request.Player2Wins, winner));
    }

    // GET /api/tournaments/2/standings
    [HttpGet("{id:long}/standings")]
    public async Task<ActionResult<List<StandingDto>>> GetStandings(long id)
    {
        if (id <= 0)
            return BadRequest("Invalid tournament id");

        var registrations = await _tournamentClient.GetRegistrationsAsync(id);
        var rounds = await _tournamentClient.GetRoundsAsync(id);
        return Ok(SwissRules.Standings(registrations, rounds, await UsernamesAsync(registrations)));
    }

    // POST /api/tournaments/1/finish   body: { "userId": 1 }
    // UC10: the last round must be complete; the top of the final standings becomes the winner.
    [HttpPost("{id:long}/finish")]
    public async Task<ActionResult<TournamentDto>> Finish(long id, TournamentActionDto request)
    {
        if (id <= 0 || request.UserId <= 0)
            return BadRequest("Tournament and user ids must be positive");

        var user = await _userClient.GetUserAsync(request.UserId);
        var error = UserRules.CheckIsAdmin(user);
        if (error is not null)
            return StatusCode(403, error);

        var tournament = await _tournamentClient.GetTournamentAsync(id);
        var rounds = await _tournamentClient.GetRoundsAsync(id);

        error = RoundRules.CheckCanFinish(tournament, rounds);
        if (error is not null)
            return Conflict(error);

        var last = rounds.MaxBy(r => r.RoundNumber)!;
        if (last.Status != RoundRules.Finished)
            await _tournamentClient.UpdateRoundStatusAsync(last.Id, RoundRules.Finished);

        var registrations = await _tournamentClient.GetRegistrationsAsync(id);
        var standings = SwissRules.Standings(registrations, rounds);
        // a player who withdrew keeps their results but can't win
        var winner = standings.FirstOrDefault(s => !s.Withdrawn) ?? standings[0];

        return Ok(await _tournamentClient.UpdateStatusAsync(id, new UpdateTournamentStatusDto
        {
            Status = TournamentRules.Finished,
            WinnerId = winner.UserId
        }));
    }

    // user id -> username, for the standings and the round pages
    private async Task<Dictionary<long, string>> UsernamesAsync(List<RegistrationDto> registrations)
    {
        var usernames = new Dictionary<long, string>();
        foreach (var registration in registrations)
            usernames[registration.UserId] = (await _userClient.GetUserAsync(registration.UserId)).Username;
        return usernames;
    }
}
