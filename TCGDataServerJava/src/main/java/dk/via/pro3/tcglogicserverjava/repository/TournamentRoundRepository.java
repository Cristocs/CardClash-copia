package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.TournamentRoundEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface TournamentRoundRepository extends JpaRepository<TournamentRoundEntity, Long> {

  // SELECT * FROM tournament_round WHERE tournament_id = ? ORDER BY round_number
  List<TournamentRoundEntity> findByTournamentIdOrderByRoundNumberAsc(Long tournamentId);

  boolean existsByTournamentIdAndRoundNumber(Long tournamentId, int roundNumber);
}
