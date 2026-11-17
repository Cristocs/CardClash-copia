package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.AvailabilityEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.time.Instant;
import java.util.List;

@Repository
public interface AvailabilityRepository extends JpaRepository<AvailabilityEntity, Long> {

  // SELECT * FROM availability WHERE user_id = ? ORDER BY start_time
  List<AvailabilityEntity> findByUserIdOrderByStartTimeAsc(Long userId);

  // DELETE FROM availability WHERE user_id = ?  (runs inside the caller's transaction)
  void deleteByUserId(Long userId);

  // R-20: slots of other users in the same format that overlap [start, end)
  // SELECT * FROM availability WHERE format_id = ? AND user_id <> ? AND start_time < end AND end_time > start
  List<AvailabilityEntity> findByFormatIdAndUserIdNotAndStartTimeLessThanAndEndTimeGreaterThanOrderByStartTimeAsc(
      String formatId, Long userId, Instant end, Instant start);
}
