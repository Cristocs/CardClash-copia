package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.MatchRequestEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface MatchRequestRepository extends JpaRepository<MatchRequestEntity, Long> {

  // every request the user sent or received, the newest first
  List<MatchRequestEntity> findByRequesterIdOrOpponentIdOrderByCreatedAtDesc(Long requesterId, Long opponentId);
}
