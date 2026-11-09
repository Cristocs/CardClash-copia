package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.DeckEntryEntity;
import dk.via.pro3.tcglogicserverjava.entities.DeckEntryId;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface DeckEntryRepository extends JpaRepository<DeckEntryEntity, DeckEntryId> {

    // SELECT * FROM deck_entry WHERE deck_id = ?
    List<DeckEntryEntity> findByDeckId(Long deckId);

    // SELECT * FROM deck_entry WHERE deck_id IN (...), for listing many decks with one query
    List<DeckEntryEntity> findByDeckIdIn(List<Long> deckIds);
}