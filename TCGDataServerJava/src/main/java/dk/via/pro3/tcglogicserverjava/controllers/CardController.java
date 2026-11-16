package dk.via.pro3.tcglogicserverjava.controllers;


import dk.via.pro3.tcglogicserverjava.services.CardDataService;
import dk.via.tcg.grpc.*;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.springframework.grpc.server.service.GrpcService;

import java.util.List;

@GrpcService
public class CardController extends CardServiceGrpc.CardServiceImplBase {

  private final CardDataService cardDataService;

  // constructor injection, Spring passes in the service bean
  public CardController(CardDataService cardDataService) {
    this.cardDataService = cardDataService;
  }

  @Override
  public void getCardsByIds(GetCardsByIdsRequest request,
      StreamObserver<GetCardsByIdsResponse> responseObserver) {
    try {
      // unknown ids are simply missing from the list, T2 reports them as UNKNOWN_CARD
      List<CardResponse> cards = cardDataService.getCardsByIds(request.getCardIdsList());

      responseObserver.onNext(GetCardsByIdsResponse.newBuilder()
          .addAllCards(cards)
          .build());
      responseObserver.onCompleted();
    } catch (Exception e) {
      responseObserver.onError(Status.INTERNAL
          .withDescription("Could not load cards")
          .withCause(e)
          .asRuntimeException());
    }
  }

  @Override
  public void getFormat(GetFormatRequest request,
      StreamObserver<FormatResponse> responseObserver) {
    cardDataService.getFormat(request.getName())
        .ifPresentOrElse(
            format -> {
              responseObserver.onNext(format);
              responseObserver.onCompleted();
            },
            () -> responseObserver.onError(Status.NOT_FOUND
                .withDescription("Format '" + request.getName() + "' not found")
                .asRuntimeException()));
  }

  // ── R-21 Formats (UC3) ──

  @Override
  public void listFormats(Empty request, StreamObserver<ListFormatsResponse> responseObserver) {
    try {
      responseObserver.onNext(ListFormatsResponse.newBuilder()
          .addAllFormats(cardDataService.listFormats())
          .build());
      responseObserver.onCompleted();
    } catch (Exception e) {
      responseObserver.onError(Status.INTERNAL
          .withDescription("Could not load formats")
          .withCause(e)
          .asRuntimeException());
    }
  }

  @Override
  public void createFormat(FormatRequest request, StreamObserver<FormatResponse> responseObserver) {
    String problem = checkFormat(request);
    if (problem != null) {
      responseObserver.onError(Status.INVALID_ARGUMENT.withDescription(problem).asRuntimeException());
      return;
    }
    try {
      responseObserver.onNext(cardDataService.createFormat(request));
      responseObserver.onCompleted();
    } catch (IllegalStateException e) {
      // UC3 4a: the name is taken
      responseObserver.onError(Status.ALREADY_EXISTS.withDescription(e.getMessage()).asRuntimeException());
    } catch (Exception e) {
      responseObserver.onError(Status.INTERNAL
          .withDescription("Could not create format")
          .withCause(e)
          .asRuntimeException());
    }
  }

  @Override
  public void updateFormat(FormatRequest request, StreamObserver<FormatResponse> responseObserver) {
    String problem = checkFormat(request);
    if (problem != null) {
      responseObserver.onError(Status.INVALID_ARGUMENT.withDescription(problem).asRuntimeException());
      return;
    }
    try {
      cardDataService.updateFormat(request)
          .ifPresentOrElse(
              format -> {
                responseObserver.onNext(format);
                responseObserver.onCompleted();
              },
              () -> responseObserver.onError(Status.NOT_FOUND
                  .withDescription("Format '" + request.getId() + "' not found")
                  .asRuntimeException()));
    } catch (Exception e) {
      responseObserver.onError(Status.INTERNAL
          .withDescription("Could not update format")
          .withCause(e)
          .asRuntimeException());
    }
  }

  // Basic checks so T3 never stores a broken format; the full rules (UC3 2a, 4b) are in T2.
  private static String checkFormat(FormatRequest request) {
    if (request.getId().isBlank()) {
      return "Format id is required";
    }
    if (request.getDeckSize() <= 0 || request.getMaxCopies() <= 0 || request.getMaxAceSpec() < 0) {
      return "Deck size and max copies must be above 0, max ACE SPEC cannot be negative";
    }
    return null;
  }
}
