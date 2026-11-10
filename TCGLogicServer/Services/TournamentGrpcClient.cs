using System.Globalization;
using TCG.Grpc;
using TCG.Shared.Dtos;

namespace TCGLogicServer.Services;

// Talks to the Java data server (T3) for tournaments
public class TournamentGrpcClient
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

    public async Task<List<RegistrationDto>> SetSeedsAsync(long tournamentId, SetSeedsDto request)
    {
        var grpcRequest = new SetSeedsRequest { TournamentId = tournamentId };
        grpcRequest.Seeds.AddRange(request.Seeds.Select(s => new SeedMessage
        {
            UserId = s.UserId,
            Seed = s.Seed
        }));

        var response = await _client.SetSeedsAsync(grpcRequest);
        return response.Registrations.Select(ToRegistrationDto).ToList();
    }

    // turns a registration from t3 into a DTO for blazor
    private static RegistrationDto ToRegistrationDto(RegistrationResponse r) => new()
    {
        TournamentId = r.TournamentId,
        UserId = r.UserId,
        DeckId = r.DeckId,
        Seed = r.HasSeed ? r.Seed : null,
        EliminatedInRound = r.HasEliminatedInRound ? r.EliminatedInRound : null,
        RegisteredAt = DateTimeOffset.Parse(r.RegisteredAt, CultureInfo.InvariantCulture)
    };
    

    // gRPC message -> DTO for Blazor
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
