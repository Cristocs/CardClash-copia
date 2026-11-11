package dk.via.pro3.tcglogicserverjava.services;

import dk.via.pro3.tcglogicserverjava.entities.DeckEntity;
import dk.via.pro3.tcglogicserverjava.entities.DeckEntryEntity;
import dk.via.pro3.tcglogicserverjava.mappers.DtoMapper;
import dk.via.pro3.tcglogicserverjava.repository.DeckEntryRepository;
import dk.via.pro3.tcglogicserverjava.repository.DeckRepository;
import dk.via.tcg.grpc.DeckEntryMessage;
import dk.via.tcg.grpc.DeckResponse;
import dk.via.tcg.grpc.ListDecksResponse;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;

// Reads/writes the deck and deck_entry tables
@Service
@Transactional(readOnly = true)
public class DeckDataService {

    private final DeckRepository deckRepository;
    private final DeckEntryRepository deckEntryRepository;

    public DeckDataService(DeckRepository deckRepository, DeckEntryRepository deckEntryRepository) {
        this.deckRepository = deckRepository;
        this.deckEntryRepository = deckEntryRepository;
    }

    // the deck and all its cards are saved together and if one card fails, nothing is saved
    @Transactional
    public DeckResponse createDeck(long ownerId, String name, String formatId,
                                   List<DeckEntryMessage> entries) {
        // saveAndFlush: fails here if the owner or format does not exist
        DeckEntity deck = deckRepository.saveAndFlush(new DeckEntity(ownerId, name, formatId));

        List<DeckEntryEntity> rows = entries.stream()
                .map(e -> new DeckEntryEntity(deck.getId(), e.getCardId(), e.getQuantity()))
                .toList();

        // fails here if a card does not exist, and the deck row above is rolled back too
        List<DeckEntryEntity> saved = deckEntryRepository.saveAllAndFlush(rows);

        return DtoMapper.toDeckResponse(deck, saved);
    }

    public Optional<DeckResponse> getDeck(long deckId) {
        return deckRepository.findById(deckId)
                .map(deck -> DtoMapper.toDeckResponse(deck, deckEntryRepository.findByDeckId(deckId)));
    }

    // Newest deck first. A user with no decks just gets an empty list.
    public ListDecksResponse listDecksByOwner(long ownerId) {
        List<DeckEntity> decks = deckRepository.findByOwnerIdOrderByCreatedAtDesc(ownerId);
        if (decks.isEmpty()) {
            return ListDecksResponse.getDefaultInstance();
        }

        // one query for the cards of all decks, then sorted by deck
        Map<Long, List<DeckEntryEntity>> entriesByDeck = deckEntryRepository
                .findByDeckIdIn(decks.stream().map(DeckEntity::getId).toList())
                .stream()
                .collect(Collectors.groupingBy(DeckEntryEntity::getDeckId));

        return ListDecksResponse.newBuilder()
                .addAllDecks(decks.stream()
                        .map(deck -> DtoMapper.toDeckResponse(deck, entriesByDeck.getOrDefault(deck.getId(), List.of())))
                        .toList())
                .build();
    }
}