package dk.via.pro3.tcglogicserverjava.services;

import dk.via.pro3.tcglogicserverjava.entities.TournamentMatchEntity;
import dk.via.pro3.tcglogicserverjava.entities.TournamentRegistrationEntity;
import dk.via.pro3.tcglogicserverjava.entities.TournamentRegistrationId;
import dk.via.pro3.tcglogicserverjava.entities.TournamentRoundEntity;
import dk.via.pro3.tcglogicserverjava.mappers.DtoMapper;
import dk.via.pro3.tcglogicserverjava.repository.TournamentMatchRepository;
import dk.via.pro3.tcglogicserverjava.repository.TournamentRegistrationRepository;
import dk.via.pro3.tcglogicserverjava.repository.TournamentRoundRepository;
import dk.via.tcg.grpc.CreateMatchMessage;
import dk.via.tcg.grpc.ListRoundsResponse;
import dk.via.tcg.grpc.MatchResponse;
import dk.via.tcg.grpc.RoundResponse;
import org.springframework.dao.DuplicateKeyException;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

// Reads/writes tournament_round and tournament_match (R-12).
// The Swiss pairing is worked out in T2; here we only save it, and keep each player's record
// up to date in the same transaction as the match, so a result is never counted twice.
@Service
@Transactional(readOnly = true)
public class RoundDataService {

  private final TournamentRoundRepository roundRepository;
  private final TournamentMatchRepository matchRepository;
  private final TournamentRegistrationRepository registrationRepository;

  public RoundDataService(TournamentRoundRepository roundRepository,
      TournamentMatchRepository matchRepository,
      TournamentRegistrationRepository registrationRepository) {
    this.roundRepository = roundRepository;
    this.matchRepository = matchRepository;
    this.registrationRepository = registrationRepository;
  }

  // Saves the round and all its pairings together. A bye counts as a win right away.
  // throws DuplicateKeyException if the tournament already has a round with this number
  // throws IllegalArgumentException if a player is not registered for the tournament
  @Transactional
  public RoundResponse createRound(long tournamentId, int roundNumber, List<CreateMatchMessage> pairings) {
    if (roundRepository.existsByTournamentIdAndRoundNumber(tournamentId, roundNumber)) {
      throw new DuplicateKeyException("Round " + roundNumber + " already exists");
    }
    // saveAndFlush: fails here if the tournament does not exist
    TournamentRoundEntity round = roundRepository.saveAndFlush(new TournamentRoundEntity(tournamentId, roundNumber));

    List<TournamentMatchEntity> matches = new ArrayList<>();
    for (CreateMatchMessage pairing : pairings) {
      Long player2Id = pairing.hasPlayer2Id() ? pairing.getPlayer2Id() : null;
      TournamentMatchEntity match = new TournamentMatchEntity(
          round.getId(), pairing.getTableNumber(), pairing.getPlayer1Id(), player2Id);

      if (match.isBye()) {
        TournamentRegistrationEntity player = findRegistration(tournamentId, match.getPlayer1Id());
        player.setWins(player.getWins() + 1);
        registrationRepository.save(player);
      }
      matches.add(matchRepository.save(match));
    }
    matchRepository.flush();
    return DtoMapper.toRoundResponse(round, matches);
  }

  // every round of the tournament with its matches, ordered by round number
  public ListRoundsResponse getRounds(long tournamentId) {
    return ListRoundsResponse.newBuilder()
        .setTournamentId(tournamentId)
        .addAllRounds(roundRepository.findByTournamentIdOrderByRoundNumberAsc(tournamentId)
            .stream()
            .map(round -> DtoMapper.toRoundResponse(round,
                matchRepository.findByRoundIdOrderByTableNumberAsc(round.getId())))
            .toList())
        .build();
  }

  // returns empty if the round does not exist
  @Transactional
  public Optional<RoundResponse> updateRoundStatus(long roundId, String status) {
    Optional<TournamentRoundEntity> found = roundRepository.findById(roundId);
    if (found.isEmpty()) {
      return Optional.empty();
    }
    TournamentRoundEntity round = found.get();
    round.setStatus(status);
    roundRepository.saveAndFlush(round);
    return Optional.of(DtoMapper.toRoundResponse(round,
        matchRepository.findByRoundIdOrderByTableNumberAsc(roundId)));
  }

  // UC9: saves the result and updates both players' record.
  // returns empty if the match does not exist
  // throws IllegalStateException if the match is a bye or already has a result
  // throws IllegalArgumentException if the winner is not one of the two players
  @Transactional
  public Optional<MatchResponse> updateMatchResult(long matchId, int player1Wins, int player2Wins, Long winnerId) {
    Optional<TournamentMatchEntity> found = matchRepository.findById(matchId);
    if (found.isEmpty()) {
      return Optional.empty();
    }
    TournamentMatchEntity match = found.get();
    if (match.isBye()) {
      throw new IllegalStateException("A bye has no result to enter");
    }
    if (!match.getStatus().equals("PENDING")) {
      throw new IllegalStateException("This match already has a result");
    }
    if (winnerId != null && !winnerId.equals(match.getPlayer1Id()) && !winnerId.equals(match.getPlayer2Id())) {
      throw new IllegalArgumentException("The winner must be one of the two players");
    }

    long tournamentId = roundRepository.findById(match.getRoundId())
        .orElseThrow(() -> new IllegalStateException("The round of this match does not exist"))
        .getTournamentId();
    TournamentRegistrationEntity player1 = findRegistration(tournamentId, match.getPlayer1Id());
    TournamentRegistrationEntity player2 = findRegistration(tournamentId, match.getPlayer2Id());

    if (winnerId == null) {
      player1.setDraws(player1.getDraws() + 1);
      player2.setDraws(player2.getDraws() + 1);
    } else if (winnerId.equals(match.getPlayer1Id())) {
      player1.setWins(player1.getWins() + 1);
      player2.setLosses(player2.getLosses() + 1);
    } else {
      player2.setWins(player2.getWins() + 1);
      player1.setLosses(player1.getLosses() + 1);
    }
    match.setResult(player1Wins, player2Wins, winnerId);

    registrationRepository.save(player1);
    registrationRepository.save(player2);
    return Optional.of(DtoMapper.toMatchResponse(matchRepository.saveAndFlush(match)));
  }

  private TournamentRegistrationEntity findRegistration(long tournamentId, long userId) {
    return registrationRepository.findById(new TournamentRegistrationId(tournamentId, userId))
        .orElseThrow(() -> new IllegalArgumentException(
            "User " + userId + " is not registered for tournament " + tournamentId));
  }
}
