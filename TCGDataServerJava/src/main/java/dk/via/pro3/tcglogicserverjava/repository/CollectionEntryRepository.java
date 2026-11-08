package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.CollectionEntryEntity;
import dk.via.pro3.tcglogicserverjava.entities.CollectionEntryId;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface CollectionEntryRepository
    extends JpaRepository<CollectionEntryEntity, CollectionEntryId> {

  // Spring builds the query from the method name:
  // SELECT * FROM collection_entry WHERE user_id = ?
  List<CollectionEntryEntity> findByUserId(Long userId);
}