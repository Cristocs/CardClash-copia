package dk.via.pro3.tcglogicserverjava.services;

import dk.via.pro3.tcglogicserverjava.entities.TournamentEntity;
import dk.via.pro3.tcglogicserverjava.mappers.DtoMapper;
import dk.via.pro3.tcglogicserverjava.repository.TournamentRepository;
import dk.via.tcg.grpc.ListTournamentsResponse;
import dk.via.tcg.grpc.TournamentResponse;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Instant;
import java.util.List;
import java.util.Optional;

// Reads/writes the tournament table and maps rows to gRPC messages. Rules live in T2.
@Service
@Transactional(readOnly = true)
public class TournamentDataService {

  private final TournamentRepository tournamentRepository;

  public TournamentDataService(TournamentRepository tournamentRepository) {
    this.tournamentRepository = tournamentRepository;
  }

  @Transactional
  public TournamentResponse createTournament(String name, long organizerId, String formatId,
      Instant startTime, int maxPlayers) {
    TournamentEntity tournament =
        new TournamentEntity(name, organizerId, formatId, startTime, maxPlayers);
    // saveAndFlush: if the organizer or format does not exist, it fails here (not later)
    return DtoMapper.toTournamentResponse(tournamentRepository.saveAndFlush(tournament));
  }

  public Optional<TournamentResponse> getTournament(long id) {
    return tournamentRepository.findById(id).map(DtoMapper::toTournamentResponse);
  }

  // status == null means "all tournaments"
  public ListTournamentsResponse listTournaments(String status) {
    List<TournamentEntity> tournaments = status == null
        ? tournamentRepository.findAllByOrderByStartTimeAsc()
        : tournamentRepository.findByStatusOrderByStartTimeAsc(status);

    return ListTournamentsResponse.newBuilder()
        .addAllTournaments(tournaments.stream()
            .map(DtoMapper::toTournamentResponse)
            .toList())
        .build();
  }

  // Returns empty if the tournament does not exist
  @Transactional
  public Optional<TournamentResponse> updateStatus(long id, String status, Long winnerId) {
    Optional<TournamentEntity> found = tournamentRepository.findById(id);
    if (found.isEmpty()) {
      return Optional.empty();
    }
    TournamentEntity tournament = found.get();
    tournament.setStatus(status);
    if (winnerId != null) {
      tournament.setWinnerId(winnerId);
    }
    // saveAndFlush: if the winner user does not exist, it fails here (not later)
    return Optional.of(DtoMapper.toTournamentResponse(tournamentRepository.saveAndFlush(tournament)));
  }
}
