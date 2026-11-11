package dk.via.pro3.tcglogicserverjava.controllers;

import dk.via.pro3.tcglogicserverjava.services.TradeDataService;
import dk.via.tcg.grpc.*;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.grpc.server.service.GrpcService;
import java.util.List;
import java.util.Set;

// gRPC entry point for trade_service.proto. T2 calls this.
// Listings: S1-13 (Cristobal). Trades (#48, Claudiu) add their methods to this class.
@GrpcService
public class TradeController extends TradeServiceGrpc.TradeServiceImplBase {

  private final TradeDataService tradeDataService;

  // the statuses UpdateTradeStatus can set. COMPLETED only happens through ConfirmTrade
  private static final Set<String> TRADE_STATUSES = Set.of("ACCEPTED", "DECLINED", "CANCELLED");

  public TradeController(TradeDataService tradeDataService) {
    this.tradeDataService = tradeDataService;
  }

  // ── Listings ──

  @Override
  public void createListing(CreateListingRequest request,
      StreamObserver<ListingResponse> responseObserver) {
    if (request.getCardId().isBlank()) {
      responseObserver.onError(invalid("Card id is required"));
      return;
    }
    if (request.getQuantity() <= 0) {
      responseObserver.onError(invalid("Quantity must be at least 1"));
      return;
    }
    try {
      responseObserver.onNext(tradeDataService.createListing(
          request.getUserId(), request.getCardId(), request.getQuantity()));
      responseObserver.onCompleted();
    } catch (DataIntegrityViolationException e) {
      // foreign key failed: the user_id or card_id does not exist
      responseObserver.onError(notFound("User or card does not exist"));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not create listing", e));
    }
  }

  @Override
  public void listOpenListings(ListOpenListingsRequest request,
      StreamObserver<ListListingsResponse> responseObserver) {
    // optional field: not set = every card
    String cardId = request.hasCardId() ? request.getCardId() : null;
    try {
      responseObserver.onNext(tradeDataService.listOpenListings(cardId));
      responseObserver.onCompleted();
    } catch (Exception e) {
      responseObserver.onError(internal("Could not load listings", e));
    }
  }

  @Override
  public void listListingsByUser(IdRequest request,
      StreamObserver<ListListingsResponse> responseObserver) {
    try {
      // request.getId() is the user id
      responseObserver.onNext(tradeDataService.listListingsByUser(request.getId()));
      responseObserver.onCompleted();
    } catch (Exception e) {
      responseObserver.onError(internal("Could not load listings", e));
    }
  }

  // UC14: change the card or the quantity of an open listing
  @Override
  public void updateListing(UpdateListingRequest request,
      StreamObserver<ListingResponse> responseObserver) {
    if (request.getCardId().isBlank()) {
      responseObserver.onError(invalid("Card id is required"));
      return;
    }
    if (request.getQuantity() <= 0) {
      responseObserver.onError(invalid("Quantity must be at least 1"));
      return;
    }
    try {
      tradeDataService.updateListing(request.getListingId(), request.getCardId(), request.getQuantity())
          .ifPresentOrElse(
              listing -> {
                responseObserver.onNext(listing);
                responseObserver.onCompleted();
              },
              () -> responseObserver.onError(notFound("Listing " + request.getListingId() + " not found")));
    } catch (IllegalStateException e) {
      // the listing is CLOSED
      responseObserver.onError(Status.FAILED_PRECONDITION
          .withDescription(e.getMessage())
          .asRuntimeException());
    } catch (DataIntegrityViolationException e) {
      // foreign key failed: the new card_id does not exist
      responseObserver.onError(notFound("Card does not exist"));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not update listing", e));
    }
  }

  @Override
  public void closeListing(IdRequest request,
      StreamObserver<ListingResponse> responseObserver) {
    try {
      // request.getId() is the listing id
      tradeDataService.closeListing(request.getId())
          .ifPresentOrElse(
              listing -> {
                responseObserver.onNext(listing);
                responseObserver.onCompleted();
              },
              () -> responseObserver.onError(notFound("Listing " + request.getId() + " not found")));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not close listing", e));
    }
  }
  // UC15-an offer of one card for a listed card. Checks that the offer has the right shape,
  // the rules are checked in T2
  @Override
  public void createTrade(CreateTradeRequest request,
                          StreamObserver<TradeResponse> responseObserver) {
    long offererId = request.getOffererId();
    long receiverId = request.getReceiverId();
    List<TradeItemMessage> items = request.getItemsList();

    if (offererId <= 0 || receiverId <= 0) {
      responseObserver.onError(invalid("Offerer and receiver ids must be positive"));
      return;
    }
    if (offererId == receiverId) {
      responseObserver.onError(invalid("A user can't trade with themselves"));
      return;
    }
    if (items.size() != 2) {
      responseObserver.onError(invalid("A trade has exactly two cards, the listed one and the offered one"));
      return;
    }
    for (TradeItemMessage item : items) {
      if (item.getCardId().isBlank()) {
        responseObserver.onError(invalid("Card id is required"));
        return;
      }
      if (item.getQuantity() <= 0) {
        responseObserver.onError(invalid("Quantity must be at least 1"));
        return;
      }
    }

    // one card comes from the receiver's listing, the other is what the offerer gives
    TradeItemMessage listed = items.stream().filter(TradeItemMessage::hasListingId).findFirst().orElse(null);
    TradeItemMessage offered = items.stream().filter(i -> !i.hasListingId()).findFirst().orElse(null);
    if (listed == null || offered == null) {
      responseObserver.onError(invalid("Exactly one card must point at a listing"));
      return;
    }
    if (listed.getFromUserId() != receiverId || offered.getFromUserId() != offererId) {
      responseObserver.onError(invalid("The listed card must come from the receiver and the offered card from the offerer"));
      return;
    }

    try {
      responseObserver.onNext(tradeDataService.createTrade(offererId, receiverId, items));
      responseObserver.onCompleted();
    } catch (DataIntegrityViolationException e) {
      // foreign key failed: a user, card or listing does not exist. Nothing was saved.
      responseObserver.onError(Status.NOT_FOUND
              .withDescription("User, card or listing does not exist")
              .asRuntimeException());
    } catch (Exception e) {
      responseObserver.onError(internal("Could not create trade", e));
    }
  }

  @Override
  public void getTrade(IdRequest request,
                       StreamObserver<TradeResponse> responseObserver) {
    try {
      // request.getId() is the trade id
      tradeDataService.getTrade(request.getId())
              .ifPresentOrElse(
                      trade -> {
                        responseObserver.onNext(trade);
                        responseObserver.onCompleted();
                      },
                      () -> responseObserver.onError(notFound("Trade " + request.getId() + " not found")));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not load trade", e));
    }
  }

  @Override
  public void listTradesByUser(IdRequest request,
                               StreamObserver<ListTradesResponse> responseObserver) {
    try {
      // request.getId() is the user id, as offerer or receiver
      responseObserver.onNext(tradeDataService.listTradesByUser(request.getId()));
      responseObserver.onCompleted();
    } catch (Exception e) {
      responseObserver.onError(internal("Could not load trades", e));
    }
  }

  // accept, decline or cancel an offer
  @Override
  public void updateTradeStatus(UpdateTradeStatusRequest request,
                                StreamObserver<TradeResponse> responseObserver) {
    if (!TRADE_STATUSES.contains(request.getStatus())) {
      responseObserver.onError(invalid("Status must be ACCEPTED, DECLINED or CANCELLED"));
      return;
    }
    try {
      tradeDataService.updateTradeStatus(request.getTradeId(), request.getStatus())
              .ifPresentOrElse(
                      trade -> {
                        responseObserver.onNext(trade);
                        responseObserver.onCompleted();
                      },
                      () -> responseObserver.onError(notFound("Trade " + request.getTradeId() + " not found")));
    } catch (IllegalStateException e) {
      // e.g. trying to accept a trade that was already declined
      responseObserver.onError(Status.FAILED_PRECONDITION
              .withDescription(e.getMessage())
              .asRuntimeException());
    } catch (Exception e) {
      responseObserver.onError(internal("Could not update trade", e));
    }
  }

  // one user says the cards were swapped. The trade completes when both have.
  @Override
  public void confirmTrade(ConfirmTradeRequest request,
                           StreamObserver<TradeResponse> responseObserver) {
    try {
      tradeDataService.confirmTrade(request.getTradeId(), request.getUserId())
              .ifPresentOrElse(
                      trade -> {
                        responseObserver.onNext(trade);
                        responseObserver.onCompleted();
                      },
                      () -> responseObserver.onError(notFound("Trade " + request.getTradeId() + " not found")));
    } catch (IllegalStateException e) {
      // the trade is not ACCEPTED (still an offer, declined, cancelled or already completed)
      responseObserver.onError(Status.FAILED_PRECONDITION
              .withDescription(e.getMessage())
              .asRuntimeException());
    } catch (IllegalArgumentException e) {
      // the user is not the offerer or the receiver
      responseObserver.onError(invalid(e.getMessage()));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not confirm trade", e));
    }
  }


  private static RuntimeException invalid(String message) {
    return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
  }

  private static RuntimeException notFound(String message) {
    return Status.NOT_FOUND.withDescription(message).asRuntimeException();
  }

  private static RuntimeException internal(String message, Exception cause) {
    return Status.INTERNAL.withDescription(message).withCause(cause).asRuntimeException();
  }
}