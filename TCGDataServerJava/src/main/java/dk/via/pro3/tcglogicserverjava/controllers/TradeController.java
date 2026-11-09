package dk.via.pro3.tcglogicserverjava.controllers;

import dk.via.pro3.tcglogicserverjava.services.TradeDataService;
import dk.via.tcg.grpc.*;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.grpc.server.service.GrpcService;

import java.math.BigDecimal;
import java.util.Set;

// gRPC entry point for trade_service.proto. T2 calls this.
// S1-13 (Cristobal): CreateListing, ListOpenListings, ListListingsByUser, CloseListing.
// S1-14 (Trade + items) and S1-15 (Rating) add their methods to this class.
@GrpcService
public class TradeController extends TradeServiceGrpc.TradeServiceImplBase {

  private static final Set<String> LISTING_TYPES = Set.of("HAVE", "WANT");
  private static final BigDecimal MAX_VALUE = new BigDecimal("99999999.99");  // numeric(10, 2)

  private final TradeDataService tradeDataService;

  public TradeController(TradeDataService tradeDataService) {
    this.tradeDataService = tradeDataService;
  }

  // ── Listings (S1-13) ──

  @Override
  public void createListing(CreateListingRequest request,
      StreamObserver<ListingResponse> responseObserver) {
    if (!LISTING_TYPES.contains(request.getType())) {
      responseObserver.onError(invalid("Type must be HAVE or WANT"));
      return;
    }
    if (request.getQuantity() <= 0) {
      responseObserver.onError(invalid("Quantity must be at least 1"));
      return;
    }
    BigDecimal value;
    try {
      value = new BigDecimal(request.getValue());  // "12.50"
    } catch (NumberFormatException e) {
      responseObserver.onError(invalid("Value must be a decimal number, e.g. 12.50"));
      return;
    }
    if (value.signum() < 0 || value.scale() > 2 || value.compareTo(MAX_VALUE) > 0) {
      responseObserver.onError(invalid("Value must be between 0 and 99999999.99 with at most 2 decimals"));
      return;
    }
    try {
      responseObserver.onNext(tradeDataService.createListing(
          request.getUserId(), request.getCardId(), request.getQuantity(), value, request.getType()));
      responseObserver.onCompleted();
    } catch (DataIntegrityViolationException e) {
      // foreign key failed: the user_id or card_id does not exist
      responseObserver.onError(Status.NOT_FOUND
          .withDescription("User or card does not exist")
          .asRuntimeException());
    } catch (Exception e) {
      responseObserver.onError(internal("Could not create listing", e));
    }
  }

  @Override
  public void listOpenListings(ListOpenListingsRequest request,
      StreamObserver<ListListingsResponse> responseObserver) {
    // optional fields: not set = no filter
    String cardId = request.hasCardId() ? request.getCardId() : null;
    String type = request.hasType() ? request.getType() : null;
    if (type != null && !LISTING_TYPES.contains(type)) {
      responseObserver.onError(invalid("Type must be HAVE or WANT"));
      return;
    }
    try {
      responseObserver.onNext(tradeDataService.listOpenListings(cardId, type));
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
              () -> responseObserver.onError(Status.NOT_FOUND
                  .withDescription("Listing " + request.getId() + " not found")
                  .asRuntimeException()));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not close listing", e));
    }
  }

  private static RuntimeException invalid(String message) {
    return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
  }

  private static RuntimeException internal(String message, Exception cause) {
    return Status.INTERNAL.withDescription(message).withCause(cause).asRuntimeException();
  }
}