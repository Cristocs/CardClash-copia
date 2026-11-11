package dk.via.pro3.tcglogicserverjava.controllers;

import dk.via.pro3.tcglogicserverjava.services.DeckDataService;
import dk.via.tcg.grpc.*;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.grpc.server.service.GrpcService;

import java.util.HashSet;
import java.util.Set;

// gRPC entry point for deck_service.proto
@GrpcService
public class DeckController extends DeckServiceGrpc.DeckServiceImplBase {

    private final DeckDataService deckDataService;

    public DeckController(DeckDataService deckDataService) {
        this.deckDataService = deckDataService;
    }

    @Override
    public void createDeck(CreateDeckRequest request, StreamObserver<DeckResponse> responseObserver) {
        // only checks the database itself needs; game rules are checked in rider
        if (request.getName().isBlank()) {
            responseObserver.onError(invalid("Deck name cannot be empty"));
            return;
        }
        if (request.getFormatId().isBlank()) {
            responseObserver.onError(invalid("Format is required"));
            return;
        }
        if (request.getEntriesCount() == 0) {
            responseObserver.onError(invalid("A deck needs at least one card"));
            return;
        }
        Set<String> seen = new HashSet<>();
        for (DeckEntryMessage entry : request.getEntriesList()) {
            if (entry.getCardId().isBlank()) {
                responseObserver.onError(invalid("Every card needs a card id"));
                return;
            }
            if (entry.getQuantity() <= 0) {
                responseObserver.onError(invalid("Quantity must be at least 1 for " + entry.getCardId()));
                return;
            }
            if (!seen.add(entry.getCardId())) {
                responseObserver.onError(invalid("Card " + entry.getCardId() + " is listed twice"));
                return;
            }
        }

        try {
            responseObserver.onNext(deckDataService.createDeck(
                    request.getOwnerId(), request.getName(), request.getFormatId(), request.getEntriesList()));
            responseObserver.onCompleted();
        } catch (DataIntegrityViolationException e) {
            // a foreign key failed and the whole deck was rolled back
            responseObserver.onError(Status.NOT_FOUND
                    .withDescription("Owner, format or one of the cards does not exist")
                    .asRuntimeException());
        } catch (Exception e) {
            responseObserver.onError(internal("Could not save deck", e));
        }
    }

    @Override
    public void getDeck(IdRequest request, StreamObserver<DeckResponse> responseObserver) {
        try {
            // request.getId() is the deck id
            deckDataService.getDeck(request.getId())
                    .ifPresentOrElse(
                            deck -> {
                                responseObserver.onNext(deck);
                                responseObserver.onCompleted();
                            },
                            () -> responseObserver.onError(Status.NOT_FOUND
                                    .withDescription("Deck " + request.getId() + " not found")
                                    .asRuntimeException()));
        } catch (Exception e) {
            responseObserver.onError(internal("Could not load deck", e));
        }
    }

    @Override
    public void listDecksByOwner(IdRequest request, StreamObserver<ListDecksResponse> responseObserver) {
        try {
            // request.getId() is the owner (user) id
            responseObserver.onNext(deckDataService.listDecksByOwner(request.getId()));
            responseObserver.onCompleted();
        } catch (Exception e) {
            responseObserver.onError(internal("Could not load decks", e));
        }
    }

    private static RuntimeException invalid(String message) {
        return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
    }

    private static RuntimeException internal(String message, Exception cause) {
        return Status.INTERNAL.withDescription(message).withCause(cause).asRuntimeException();
    }
}