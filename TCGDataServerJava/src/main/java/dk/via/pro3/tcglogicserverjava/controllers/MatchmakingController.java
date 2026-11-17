package dk.via.pro3.tcglogicserverjava.controllers;

import dk.via.pro3.tcglogicserverjava.services.MatchmakingDataService;
import dk.via.tcg.grpc.*;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.grpc.server.service.GrpcService;

import java.time.Instant;
import java.time.format.DateTimeParseException;
import java.util.ArrayList;
import java.util.List;
import java.util.Set;

// gRPC entry point for matchmaking_service.proto. T2 calls this.
// Availability: R-18 (Cristobal). Match requests: R-19 (Ania). Find opponents: R-20 (Angel).
@GrpcService
public class MatchmakingController extends MatchmakingServiceGrpc.MatchmakingServiceImplBase {

  // the answers a PENDING request can get
  private static final Set<String> ANSWERS = Set.of("ACCEPTED", "DECLINED", "CANCELLED");

  private final MatchmakingDataService matchmakingDataService;

  public MatchmakingController(MatchmakingDataService matchmakingDataService) {
    this.matchmakingDataService = matchmakingDataService;
  }

  // ── Availability ──

  @Override
  public void setAvailability(SetAvailabilityRequest request,
      StreamObserver<ListAvailabilityResponse> responseObserver) {
    if (request.getUserId() <= 0) {
      responseObserver.onError(invalid("User id must be positive"));
      return;
    }
    List<MatchmakingDataService.Slot> slots = new ArrayList<>();
    for (AvailabilitySlotMessage slot : request.getSlotsList()) {
      if (slot.getFormatId().isBlank()) {
        responseObserver.onError(invalid("Every time slot needs a format"));
        return;
      }
      Instant start;
      Instant end;
      try {
        start = Instant.parse(slot.getStartTime());
        end = Instant.parse(slot.getEndTime());
      } catch (DateTimeParseException e) {
        responseObserver.onError(invalid("Times must be ISO-8601 UTC, e.g. 2026-11-20T18:00:00Z"));
        return;
      }
      if (!end.isAfter(start)) {
        responseObserver.onError(invalid("A time slot must end after it starts"));
        return;
      }
      slots.add(new MatchmakingDataService.Slot(slot.getFormatId(), start, end));
    }
    try {
      responseObserver.onNext(matchmakingDataService.setAvailability(request.getUserId(), slots));
      responseObserver.onCompleted();
    } catch (DataIntegrityViolationException e) {
      // foreign key failed: the user or a format does not exist. Nothing was saved.
      responseObserver.onError(notFound("User or format does not exist"));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not save availability", e));
    }
  }

  @Override
  public void listAvailability(IdRequest request,
      StreamObserver<ListAvailabilityResponse> responseObserver) {
    try {
      // request.getId() is the user id
      responseObserver.onNext(matchmakingDataService.listAvailability(request.getId()));
      responseObserver.onCompleted();
    } catch (Exception e) {
      responseObserver.onError(internal("Could not load availability", e));
    }
  }

  // ── Find opponents ──

  @Override
  public void findOpponents(FindOpponentsRequest request,
      StreamObserver<FindOpponentsResponse> responseObserver) {
    if (request.getFormatId().isBlank()) {
      responseObserver.onError(invalid("Format is required"));
      return;
    }
    Instant start;
    Instant end;
    try {
      start = Instant.parse(request.getStartTime());
      end = Instant.parse(request.getEndTime());
    } catch (DateTimeParseException e) {
      responseObserver.onError(invalid("Times must be ISO-8601 UTC, e.g. 2026-11-20T18:00:00Z"));
      return;
    }
    if (!end.isAfter(start)) {
      responseObserver.onError(invalid("The end time must be after the start time"));
      return;
    }
    try {
      responseObserver.onNext(matchmakingDataService.findOpponents(
          request.getUserId(), request.getFormatId(), start, end));
      responseObserver.onCompleted();
    } catch (Exception e) {
      responseObserver.onError(internal("Could not search for opponents", e));
    }
  }

  // ── Match requests ──

  @Override
  public void sendMatchRequest(SendMatchRequestRequest request,
      StreamObserver<MatchRequestResponse> responseObserver) {
    if (request.getRequesterId() <= 0 || request.getOpponentId() <= 0) {
      responseObserver.onError(invalid("Requester and opponent ids must be positive"));
      return;
    }
    if (request.getRequesterId() == request.getOpponentId()) {
      responseObserver.onError(invalid("A user can't send a request to themselves"));
      return;
    }
    if (request.getFormatId().isBlank()) {
      responseObserver.onError(invalid("Format is required"));
      return;
    }
    Instant proposedTime;
    try {
      proposedTime = Instant.parse(request.getProposedTime());
    } catch (DateTimeParseException e) {
      responseObserver.onError(invalid("Proposed time must be ISO-8601 UTC, e.g. 2026-11-20T18:00:00Z"));
      return;
    }
    try {
      responseObserver.onNext(matchmakingDataService.sendMatchRequest(
          request.getRequesterId(), request.getOpponentId(), request.getFormatId(), proposedTime));
      responseObserver.onCompleted();
    } catch (DataIntegrityViolationException e) {
      // foreign key failed: a user or the format does not exist
      responseObserver.onError(notFound("User or format does not exist"));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not send match request", e));
    }
  }

  @Override
  public void getMatchRequest(IdRequest request,
      StreamObserver<MatchRequestResponse> responseObserver) {
    try {
      // request.getId() is the match request id
      matchmakingDataService.getMatchRequest(request.getId())
          .ifPresentOrElse(
              matchRequest -> {
                responseObserver.onNext(matchRequest);
                responseObserver.onCompleted();
              },
              () -> responseObserver.onError(notFound("Match request " + request.getId() + " not found")));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not load match request", e));
    }
  }

  @Override
  public void listMatchRequests(IdRequest request,
      StreamObserver<ListMatchRequestsResponse> responseObserver) {
    try {
      // request.getId() is the user id, as requester or opponent
      responseObserver.onNext(matchmakingDataService.listMatchRequests(request.getId()));
      responseObserver.onCompleted();
    } catch (Exception e) {
      responseObserver.onError(internal("Could not load match requests", e));
    }
  }

  @Override
  public void answerMatchRequest(AnswerMatchRequestRequest request,
      StreamObserver<MatchRequestResponse> responseObserver) {
    if (!ANSWERS.contains(request.getStatus())) {
      responseObserver.onError(invalid("Status must be ACCEPTED, DECLINED or CANCELLED"));
      return;
    }
    try {
      matchmakingDataService.answerMatchRequest(request.getRequestId(), request.getStatus())
          .ifPresentOrElse(
              matchRequest -> {
                responseObserver.onNext(matchRequest);
                responseObserver.onCompleted();
              },
              () -> responseObserver.onError(notFound("Match request " + request.getRequestId() + " not found")));
    } catch (IllegalStateException e) {
      // the request was already answered
      responseObserver.onError(Status.FAILED_PRECONDITION
          .withDescription(e.getMessage())
          .asRuntimeException());
    } catch (Exception e) {
      responseObserver.onError(internal("Could not answer match request", e));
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
