package dk.via.pro3.tcglogicserverjava.services;

import dk.via.pro3.tcglogicserverjava.entities.TournamentRegistrationEntity;
import dk.via.pro3.tcglogicserverjava.entities.TournamentRegistrationId;
import dk.via.pro3.tcglogicserverjava.mappers.DtoMapper;
import dk.via.pro3.tcglogicserverjava.repository.TournamentRegistrationRepository;
import dk.via.tcg.grpc.ListRegistrationsResponse;
import dk.via.tcg.grpc.RegistrationResponse;
import org.springframework.dao.DuplicateKeyException;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;

// Reads/writes tournament_registration. Rules (is it full, is the deck legal...) live in T2.
@Service
@Transactional(readOnly = true)
public class RegistrationDataService {

    private final TournamentRegistrationRepository registrationRepository;

    public RegistrationDataService(TournamentRegistrationRepository registrationRepository) {
        this.registrationRepository = registrationRepository;
    }

    @Transactional
    public RegistrationResponse registerPlayer(long tournamentId, long userId, long deckId) {
        // save() would quietly overwrite an existing row with the same key, so check first
        if (registrationRepository.existsById(new TournamentRegistrationId(tournamentId, userId))) {
            throw new DuplicateKeyException("User " + userId + " is already registered");
        }
        // saveAndFlush: fails here if the tournament, user or deck does not exist
        return DtoMapper.toRegistrationResponse(registrationRepository.saveAndFlush(
                new TournamentRegistrationEntity(tournamentId, userId, deckId)));
    }

    public ListRegistrationsResponse listRegistrations(long tournamentId) {
        return ListRegistrationsResponse.newBuilder()
                .addAllRegistrations(registrationRepository.findByTournamentIdOrderByRegisteredAtAsc(tournamentId)
                        .stream()
                        .map(DtoMapper::toRegistrationResponse)
                        .toList())
                .build();
    }
}
