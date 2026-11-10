package dk.via.pro3.tcglogicserverjava.services;

import dk.via.pro3.tcglogicserverjava.entities.TournamentRegistrationEntity;
import dk.via.pro3.tcglogicserverjava.entities.TournamentRegistrationId;
import dk.via.pro3.tcglogicserverjava.mappers.DtoMapper;
import dk.via.pro3.tcglogicserverjava.repository.TournamentRegistrationRepository;
import dk.via.tcg.grpc.ListRegistrationsResponse;
import dk.via.tcg.grpc.RegistrationResponse;
import dk.via.tcg.grpc.SeedMessage;
import org.springframework.dao.DuplicateKeyException;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;
import java.util.Map;
import  java.util.HashSet;
import java.util.NoSuchElementException;
import java.util.function.Function;
import java.util.stream.Collectors;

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

    // All seeds are saved together: if one user is not registered, nothing changes
    @Transactional
    public ListRegistrationsResponse setSeeds(long tournamentId, List<SeedMessage> seeds) {
        Map<Long, TournamentRegistrationEntity> byUser = registrationRepository
                .findByTournamentIdOrderByRegisteredAtAsc(tournamentId)
                .stream()
                .collect(Collectors.toMap(TournamentRegistrationEntity::getUserId, Function.identity()));

        // clear the old seeds first, so swapping two seeds does not break the "one seed per tournament" rule
        byUser.values().forEach(r -> r.setSeed(null));
        registrationRepository.flush();

        for (SeedMessage seed : seeds) {
            TournamentRegistrationEntity registration = byUser.get(seed.getUserId());
            if (registration == null) {
                throw new NoSuchElementException("User " + seed.getUserId() + " is not registered for this tournament");
            }
            registration.setSeed(seed.getSeed());
        }
        registrationRepository.flush();

        return listRegistrations(tournamentId);
    }
}