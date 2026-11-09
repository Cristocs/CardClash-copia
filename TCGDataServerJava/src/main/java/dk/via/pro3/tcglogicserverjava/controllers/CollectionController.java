package dk.via.pro3.tcglogicserverjava.controllers;

import dk.via.pro3.tcglogicserverjava.services.CollectionDataService;
import dk.via.tcg.grpc.*;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.grpc.server.service.GrpcService;

// gRPC entry point for collection_service.proto. T2 calls this.
@GrpcService
public class CollectionController extends CollectionServiceGrpc.CollectionServiceImplBase {

  private final CollectionDataService collectionDataService;

  public CollectionController(CollectionDataService collectionDataService) {
    this.collectionDataService = collectionDataService;
  }

  @Override
  public void getCollection(IdRequest request,
      StreamObserver<CollectionResponse> responseObserver) {
    try {
      // request.getId() is the user id
      responseObserver.onNext(collectionDataService.getCollection(request.getId()));
      responseObserver.onCompleted();
    } catch (Exception e) {
      responseObserver.onError(Status.INTERNAL
          .withDescription("Could not load collection")
          .withCause(e)
          .asRuntimeException());
    }
  }

  @Override
  public void setCollectionEntry(SetCollectionEntryRequest request,
      StreamObserver<CollectionEntryMessage> responseObserver) {
    if (request.getQuantity() < 0) {
      responseObserver.onError(Status.INVALID_ARGUMENT
          .withDescription("Quantity cannot be negative")
          .asRuntimeException());
      return;
    }
    try {
      responseObserver.onNext(collectionDataService.setEntry(
          request.getUserId(), request.getCardId(), request.getQuantity()));
      responseObserver.onCompleted();
    } catch (DataIntegrityViolationException e) {
      // foreign key failed: the user_id or card_id does not exist
      responseObserver.onError(Status.NOT_FOUND
          .withDescription("User or card does not exist")
          .asRuntimeException());
    } catch (Exception e) {
      responseObserver.onError(Status.INTERNAL
          .withDescription("Could not save collection entry")
          .withCause(e)
          .asRuntimeException());
    }
  }
}