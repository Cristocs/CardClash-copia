using TCG.Shared.Dtos;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Services;

// What T2 can ask about tournaments, registrations, rounds and matches.
// Implemented by TournamentGrpcClient.
public interface ITournamentClient
{
    Task<List<TournamentDto>> GetTournamentsAsync(string? status);
    Task<TournamentDto> GetTournamentAsync(long id);
    Task<TournamentDto> CreateTournamentAsync(CreateTournamentDto request);
    Task<TournamentDto> UpdateStatusAsync(long id, UpdateTournamentStatusDto request);

    Task<RegistrationDto> RegisterPlayerAsync(long tournamentId, RegisterPlayerDto request);
    Task<List<RegistrationDto>> GetRegistrationsAsync(long tournamentId);
    Task<RegistrationDto> WithdrawPlayerAsync(long tournamentId, long userId);

    Task<List<RoundDto>> GetRoundsAsync(long tournamentId);
    Task<RoundDto> CreateRoundAsync(long tournamentId, int roundNumber, List<SwissRules.Pairing> pairings);
    Task<RoundDto> UpdateRoundStatusAsync(long roundId, string status);
    Task<MatchDto> UpdateMatchResultAsync(long matchId, int player1Wins, int player2Wins, long? winnerId);
}
