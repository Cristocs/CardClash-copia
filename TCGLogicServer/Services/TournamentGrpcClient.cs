using System.Globalization;
using TCG.Grpc;
using TCG.Shared.Dtos;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Services;

// Talks to the Java data server (T3) for tournaments
public class TournamentGrpcClient : ITournamentClient
{
    private readonly TournamentService.TournamentServiceClient _client;

    public TournamentGrpcClient(TournamentService.TournamentServiceClient client)
    {
        _client = client;
    }

    // status null = all tournaments
    public async Task<List<TournamentDto>> GetTournamentsAsync(string? status)
    {
        var request = new ListTournamentsRequest();
        if (status is not null)
            request.Status = status;

        var response = await _client.ListTournamentsAsync(request);
        return response.Tournaments.Select(ToDto).ToList();
    }

    public async Task<TournamentDto> GetTournamentAsync(long id)
    {
        var response = await _client.GetTournamentAsync(new IdRequest { Id = id });
        return ToDto(response);
    }

    public async Task<TournamentDto> CreateTournamentAsync(CreateTournamentDto request)
    {
        var response = await _client.CreateTournamentAsync(new CreateTournamentRequest
        {
            Name = request.Name.Trim(),
            OrganizerId = request.OrganizerId,
            FormatId = request.FormatId.Trim().ToLowerInvariant(),   // the DB id is "standard"
            StartTime = ToIsoUtc(request.StartTime),
            MaxPlayers = request.MaxPlayers
        });
        return ToDto(response);
    }

    public async Task<TournamentDto> UpdateStatusAsync(long id, UpdateTournamentStatusDto request)
    {
        var grpcRequest = new UpdateTournamentStatusRequest
        {
            TournamentId = id,
            Status = request.Status
        };
        if (request.WinnerId is not null)
            grpcRequest.WinnerId = request.WinnerId.Value;

        var response = await _client.UpdateTournamentStatusAsync(grpcRequest);
        return ToDto(response);
    }
    public async Task<RegistrationDto> RegisterPlayerAsync(long tournamentId, RegisterPlayerDto request)
    {
        var response = await _client.RegisterPlayerAsync(new RegisterPlayerRequest
        {
            TournamentId = tournamentId,
            UserId = request.UserId,
            DeckId = request.DeckId
        });
        return ToRegistrationDto(response);
    }

    public async Task<List<RegistrationDto>> GetRegistrationsAsync(long tournamentId)
    {
        var response = await _client.ListRegistrationsAsync(new IdRequest { Id = tournamentId });
        return response.Registrations.Select(ToRegistrationDto).ToList();
    }

    // UC7: the player leaves; T3 keeps the row (and the results so far) and marks it withdrawn
    public async Task<RegistrationDto> WithdrawPlayerAsync(long tournamentId, long userId)
    {
        var response = await _client.WithdrawPlayerAsync(new WithdrawPlayerRequest
        {
            TournamentId = tournamentId,
            UserId = userId
        });
        return ToRegistrationDto(response);
    }

    // ── R-12 / R-32 Rounds + matches ──

    // every round of the tournament with its matches, ordered by round number
    public async Task<List<RoundDto>> GetRoundsAsync(long tournamentId)
    {
        var response = await _client.GetRoundsAsync(new IdRequest { Id = tournamentId });
        return response.Rounds.Select(ToRoundDto).ToList();
    }

    // saves the new round and its pairings in one go; T3 adds the win for a bye
    public async Task<RoundDto> CreateRoundAsync(long tournamentId, int roundNumber, List<SwissRules.Pairing> pairings)
    {
        var request = new CreateRoundRequest
        {
            TournamentId = tournamentId,
            RoundNumber = roundNumber
        };
        foreach (var pairing in pairings)
        {
            var match = new CreateMatchMessage
            {
                TableNumber = pairing.TableNumber,
                Player1Id = pairing.Player1Id
            };
            if (pairing.Player2Id is not null)
                match.Player2Id = pairing.Player2Id.Value;

            request.Matches.Add(match);
        }

        var response = await _client.CreateRoundAsync(request);
        return ToRoundDto(response);
    }

    public async Task<RoundDto> UpdateRoundStatusAsync(long roundId, string status)
    {
        var response = await _client.UpdateRoundStatusAsync(new UpdateRoundStatusRequest
        {
            RoundId = roundId,
            Status = status
        });
        return ToRoundDto(response);
    }

    // winnerId null = draw. T3 updates both players' records in the same transaction.
    public async Task<MatchDto> UpdateMatchResultAsync(long matchId, int player1Wins, int player2Wins, long? winnerId)
    {
        var request = new UpdateMatchResultRequest
        {
            MatchId = matchId,
            Player1Wins = player1Wins,
            Player2Wins = player2Wins
        };
        if (winnerId is not null)
            request.WinnerId = winnerId.Value;

        var response = await _client.UpdateMatchResultAsync(request);
        return ToMatchDto(response);
    }

    private static RoundDto ToRoundDto(RoundResponse r) => new()
    {
        Id = r.Id,
        TournamentId = r.TournamentId,
        RoundNumber = r.RoundNumber,
        Status = r.Status,
        Matches = r.Matches.Select(ToMatchDto).ToList()
    };

    private static MatchDto ToMatchDto(MatchResponse m) => new()
    {
        Id = m.Id,
        RoundId = m.RoundId,
        TableNumber = m.TableNumber,
        Player1Id = m.Player1Id,
        Player2Id = m.HasPlayer2Id ? m.Player2Id : null,
        Player1Wins = m.Player1Wins,
        Player2Wins = m.Player2Wins,
        WinnerId = m.HasWinnerId ? m.WinnerId : null,
        Status = m.Status
    };

    // turns a registration from t3 into a DTO for Blazor, with the player Swiss record
    private static RegistrationDto ToRegistrationDto(RegistrationResponse r) => new()
    {
        TournamentId = r.TournamentId,
        UserId = r.UserId,
        DeckId = r.DeckId,
        Wins = r.Wins,
        Losses = r.Losses,
        Draws = r.Draws,
        Withdrawn = r.Withdrawn,
        RegisteredAt = DateTimeOffset.Parse(r.RegisteredAt, CultureInfo.InvariantCulture)
    };
    

    // turns a tournament from T3 into a DTO for Blazor
    private static TournamentDto ToDto(TournamentResponse t) => new()
    {
        Id = t.Id,
        Name = t.Name,
        OrganizerId = t.OrganizerId,
        FormatId = t.FormatId,
        StartTime = DateTimeOffset.Parse(t.StartTime, CultureInfo.InvariantCulture),
        MaxPlayers = t.MaxPlayers,
        Status = t.Status,
        WinnerId = t.HasWinnerId ? t.WinnerId : null,
        CreatedAt = DateTimeOffset.Parse(t.CreatedAt, CultureInfo.InvariantCulture)
    };

    // Timestamps travel as ISO-8601 UTC strings, e.g. "2026-11-20T18:00:00Z" (see Protos/README.md)
    private static string ToIsoUtc(DateTimeOffset time) =>
        time.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
