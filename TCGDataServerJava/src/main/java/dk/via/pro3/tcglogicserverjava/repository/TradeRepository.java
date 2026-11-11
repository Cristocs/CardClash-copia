package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.TradeEntity;
import org.springframework.data.jpa.repository.JpaRepository;

import java.util.List;

public interface TradeRepository extends JpaRepository<TradeEntity, Long> {

    // every trade the user is part of, either as offerer or as receive, the new one first
    List<TradeEntity> findByOffererIdOrReceiverIdOrderByCreatedAtDesc(Long offererId, Long receiverId);
}