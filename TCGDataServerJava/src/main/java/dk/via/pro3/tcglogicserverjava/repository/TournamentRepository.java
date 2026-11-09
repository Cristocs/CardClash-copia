package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.TournamentEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface TournamentRepository extends JpaRepository<TournamentEntity, Long> {

  // SELECT * FROM tournament ORDER BY start_time
  List<TournamentEntity> findAllByOrderByStartTimeAsc();

  // SELECT * FROM tournament WHERE status = ? ORDER BY start_time
  List<TournamentEntity> findByStatusOrderByStartTimeAsc(String status);
}
