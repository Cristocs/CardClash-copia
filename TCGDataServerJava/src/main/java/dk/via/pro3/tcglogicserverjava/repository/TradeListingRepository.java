package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.TradeListingEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface TradeListingRepository extends JpaRepository<TradeListingEntity, Long> {

  // SELECT * FROM trade_listing WHERE status = ? ORDER BY created_at DESC
  List<TradeListingEntity> findByStatusOrderByCreatedAtDesc(String status);

  // SELECT * FROM trade_listing WHERE status = ? AND card_id = ? ORDER BY created_at DESC
  List<TradeListingEntity> findByStatusAndCardIdOrderByCreatedAtDesc(String status, String cardId);

  // SELECT * FROM trade_listing WHERE user_id = ? ORDER BY created_at DESC
  List<TradeListingEntity> findByUserIdOrderByCreatedAtDesc(Long userId);
}