package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.TradeItemEntity;
import org.springframework.data.jpa.repository.JpaRepository;

import java.util.Collection;
import java.util.List;

public interface TradeItemRepository extends JpaRepository<TradeItemEntity, Long> {

    List<TradeItemEntity> findByTradeId(Long tradeId);

    // loads the items of several trades in one query, used when listing a user trade
    List<TradeItemEntity> findByTradeIdIn(Collection<Long> tradeIds);

    // every trade item that points at this listing, used to decline the other offers when one is accepted
    List<TradeItemEntity> findByListingId(Long listingId);
}