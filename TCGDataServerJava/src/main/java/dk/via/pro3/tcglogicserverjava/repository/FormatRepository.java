package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.FormatEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

// findById("standard") -> SELECT ... FROM format WHERE id = 'standard'
@Repository
public interface FormatRepository extends JpaRepository<FormatEntity, String> {
}
