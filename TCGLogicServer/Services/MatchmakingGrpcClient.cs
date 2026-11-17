using System.Globalization;
using TCG.Grpc;
using TCG.Shared.Dtos;

namespace TCGLogicServer.Services;

// Talks to the Java data server (T3) for casual matchmaking (UC11, UC12).
// Availability: R-18 (Cristobal). Match requests: R-19 / R-38 (Ania). Find opponents: R-20 (Angel).
public class MatchmakingGrpcClient
{
    private readonly MatchmakingService.MatchmakingServiceClient _client;

    public MatchmakingGrpcClient(MatchmakingService.MatchmakingServiceClient client)
    {
        _client = client;
    }

    // ── Availability ──

    public async Task<List<AvailabilitySlotDto>> GetAvailabilityAsync(long userId)
    {
        var response = await _client.ListAvailabilityAsync(new IdRequest { Id = userId });
        return response.Slots.Select(ToSlotDto).ToList();
    }

    // replaces all the user's slots; an empty list removes them all
    public async Task<List<AvailabilitySlotDto>> SetAvailabilityAsync(long userId, List<AvailabilitySlotDto> slots)
    {
        var request = new SetAvailabilityRequest { UserId = userId };
        request.Slots.Add(slots.Select(s => new AvailabilitySlotMessage
        {
            FormatId = s.FormatId.Trim().ToLowerInvariant(),   // the DB id is "standard"
            StartTime = ToIsoUtc(s.StartTime),
            EndTime = ToIsoUtc(s.EndTime)
        }));

        var response = await _client.SetAvailabilityAsync(request);
        return response.Slots.Select(ToSlotDto).ToList();
    }

    // ── Find opponents ──

    public async Task<List<OpponentDto>> FindOpponentsAsync(long userId, string formatId, DateTimeOffset start, DateTimeOffset end)
    {
        var response = await _client.FindOpponentsAsync(new FindOpponentsRequest
        {
            UserId = userId,
            FormatId = formatId.Trim().ToLowerInvariant(),
            StartTime = ToIsoUtc(start),
            EndTime = ToIsoUtc(end)
        });
        return response.Opponents.Select(o => new OpponentDto
        {
            UserId = o.UserId,
            Username = o.Username,
            FormatId = o.FormatId,
            StartTime = DateTimeOffset.Parse(o.StartTime, CultureInfo.InvariantCulture),
            EndTime = DateTimeOffset.Parse(o.EndTime, CultureInfo.InvariantCulture)
        }).ToList();
    }

    // ── Match requests ──

    public async Task<MatchRequestDto> SendMatchRequestAsync(SendMatchRequestDto request)
    {
        var response = await _client.SendMatchRequestAsync(new SendMatchRequestRequest
        {
            RequesterId = request.RequesterId,
            OpponentId = request.OpponentId,
            FormatId = request.FormatId.Trim().ToLowerInvariant(),
            ProposedTime = ToIsoUtc(request.ProposedTime)
        });
        return ToRequestDto(response);
    }

    public async Task<MatchRequestDto> GetMatchRequestAsync(long id)
    {
        var response = await _client.GetMatchRequestAsync(new IdRequest { Id = id });
        return ToRequestDto(response);
    }

    public async Task<List<MatchRequestDto>> GetMatchRequestsAsync(long userId)
    {
        var response = await _client.ListMatchRequestsAsync(new IdRequest { Id = userId });
        return response.Requests.Select(ToRequestDto).ToList();
    }

    // status = ACCEPTED, DECLINED or CANCELLED; T3 only answers PENDING requests
    public async Task<MatchRequestDto> AnswerMatchRequestAsync(long id, string status)
    {
        var response = await _client.AnswerMatchRequestAsync(new AnswerMatchRequestRequest
        {
            RequestId = id,
            Status = status
        });
        return ToRequestDto(response);
    }

    private static AvailabilitySlotDto ToSlotDto(AvailabilityResponse a) => new()
    {
        Id = a.Id,
        FormatId = a.FormatId,
        StartTime = DateTimeOffset.Parse(a.StartTime, CultureInfo.InvariantCulture),
        EndTime = DateTimeOffset.Parse(a.EndTime, CultureInfo.InvariantCulture)
    };

    private static MatchRequestDto ToRequestDto(MatchRequestResponse r) => new()
    {
        Id = r.Id,
        RequesterId = r.RequesterId,
        OpponentId = r.OpponentId,
        FormatId = r.FormatId,
        ProposedTime = DateTimeOffset.Parse(r.ProposedTime, CultureInfo.InvariantCulture),
        Status = r.Status,
        CreatedAt = DateTimeOffset.Parse(r.CreatedAt, CultureInfo.InvariantCulture)
    };

    // Timestamps travel as ISO-8601 UTC strings, e.g. "2026-11-20T18:00:00Z" (see Protos/README.md)
    private static string ToIsoUtc(DateTimeOffset time) =>
        time.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
