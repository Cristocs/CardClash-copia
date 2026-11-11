package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.TournamentRegistrationEntity;
import dk.via.pro3.tcglogicserverjava.entities.TournamentRegistrationId;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface TournamentRegistrationRepository
        extends JpaRepository<TournamentRegistrationEntity, TournamentRegistrationId> {

    // SELECT * FROM tournament_registration WHERE tournament_id = ? ORDER BY registered_at
    List<TournamentRegistrationEntity> findByTournamentIdOrderByRegisteredAtAsc(Long tournamentId);
}