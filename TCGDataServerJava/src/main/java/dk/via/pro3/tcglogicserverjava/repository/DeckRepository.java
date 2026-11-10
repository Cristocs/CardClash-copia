package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.DeckEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface DeckRepository extends JpaRepository<DeckEntity, Long> {

    // SELECT * FROM deck WHERE owner_id = ? ORDER BY created_at DESC
    List<DeckEntity> findByOwnerIdOrderByCreatedAtDesc(Long ownerId);
}