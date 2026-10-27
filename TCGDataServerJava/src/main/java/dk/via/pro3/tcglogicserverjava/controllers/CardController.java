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
}