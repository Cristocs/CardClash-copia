package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.CardEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

// Spring Data generates the implementation (the DAO) at startup.
// findAllById(ids) runs ONE query: SELECT ... FROM card WHERE id IN (...)
@Repository
public interface CardRepository extends JpaRepository<CardEntity, String> {
}
