package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.TournamentMatchEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface TournamentMatchRepository extends JpaRepository<TournamentMatchEntity, Long> {

  // SELECT * FROM tournament_match WHERE round_id = ? ORDER BY table_number
  List<TournamentMatchEntity> findByRoundIdOrderByTableNumberAsc(Long roundId);
}
