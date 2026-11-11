package dk.via.pro3.tcglogicserverjava.controllers;

import dk.via.pro3.tcglogicserverjava.services.TradeDataService;
import dk.via.tcg.grpc.*;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.grpc.server.service.GrpcService;

// gRPC entry point for trade_service.proto. T2 calls this.
// Listings: S1-13 (Cristobal). Trades (#48, Claudiu) add their methods to this class.
@GrpcService
public class TradeController extends TradeServiceGrpc.TradeServiceImplBase {

  private final TradeDataService tradeDataService;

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