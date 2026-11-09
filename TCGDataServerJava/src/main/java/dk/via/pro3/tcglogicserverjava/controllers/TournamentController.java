package dk.via.pro3.tcglogicserverjava.controllers;

import dk.via.pro3.tcglogicserverjava.services.TournamentDataService;
import dk.via.tcg.grpc.*;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.grpc.server.service.GrpcService;

import java.time.Instant;
import java.time.format.DateTimeParseException;
import java.util.Set;

// gRPC entry point for tournament_service.proto. T2 calls this.
// S1-10 (Ania): CreateTournament, GetTournament, ListTournaments, UpdateTournamentStatus.
// S1-11 (Registration) and S1-12 (Round + Match) add their methods to this class.
@GrpcService
public class TournamentController extends TournamentServiceGrpc.TournamentServiceImplBase {

  private static final Set<String> STATUSES = Set.of("REGISTRATION", "RUNNING", "FINISHED");
  private static final Set<Integer> PLAYER_COUNTS = Set.of(2, 4, 8, 16, 32, 64);

  private final TournamentDataService tournamentDataService;

  public TournamentController(TournamentDataService tournamentDataService) {
    this.tournamentDataService = tournamentDataService;
  }

  @Override
  public void createTournament(CreateTournamentRequest request,
      StreamObserver<TournamentResponse> responseObserver) {
    if (request.getName().isBlank()) {
      responseObserver.onError(invalid("Name cannot be empty"));
      return;
    }
    if (!PLAYER_COUNTS.contains(request.getMaxPlayers())) {
      responseObserver.onError(invalid("Max players must be 2, 4, 8, 16, 32 or 64"));
      return;
    }
    Instant startTime;
    try {
      startTime = Instant.parse(request.getStartTime());  // "2026-11-20T18:00:00Z"
    } catch (DateTimeParseException e) {
      responseObserver.onError(invalid("Start time must be ISO-8601 UTC, e.g. 2026-11-20T18:00:00Z"));
      return;
    }
    try {
      responseObserver.onNext(tournamentDataService.createTournament(
          request.getName(), request.getOrganizerId(), request.getFormatId(),
          startTime, request.getMaxPlayers()));
      responseObserver.onCompleted();
    } catch (DataIntegrityViolationException e) {
      // foreign key failed: the organizer_id or format_id does not exist
      responseObserver.onError(Status.NOT_FOUND
          .withDescription("Organizer or format does not exist")
          .asRuntimeException());
    } catch (Exception e) {
      responseObserver.onError(internal("Could not create tournament", e));
    }
  }

  @Override
  public void getTournament(IdRequest request,
      StreamObserver<TournamentResponse> responseObserver) {
    try {
      // request.getId() is the tournament id
      tournamentDataService.getTournament(request.getId())
          .ifPresentOrElse(
              tournament -> {
                responseObserver.onNext(tournament);
                responseObserver.onCompleted();
              },
              () -> responseObserver.onError(notFound(request.getId())));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not load tournament", e));
    }
  }

  @Override
  public void listTournaments(ListTournamentsRequest request,
      StreamObserver<ListTournamentsResponse> responseObserver) {
    // status not set = all tournaments
    String status = request.hasStatus() ? request.getStatus() : null;
    if (status != null && !STATUSES.contains(status)) {
      responseObserver.onError(invalid("Status must be REGISTRATION, RUNNING or FINISHED"));
      return;
    }
    try {
      responseObserver.onNext(tournamentDataService.listTournaments(status));
      responseObserver.onCompleted();
    } catch (Exception e) {
      responseObserver.onError(internal("Could not load tournaments", e));
    }
  }

  @Override
  public void updateTournamentStatus(UpdateTournamentStatusRequest request,
      StreamObserver<TournamentResponse> responseObserver) {
    if (!STATUSES.contains(request.getStatus())) {
      responseObserver.onError(invalid("Status must be REGISTRATION, RUNNING or FINISHED"));
      return;
    }
    Long winnerId = request.hasWinnerId() ? request.getWinnerId() : null;
    try {
      tournamentDataService.updateStatus(request.getTournamentId(), request.getStatus(), winnerId)
          .ifPresentOrElse(
              tournament -> {
                responseObserver.onNext(tournament);
                responseObserver.onCompleted();
              },
              () -> responseObserver.onError(notFound(request.getTournamentId())));
    } catch (DataIntegrityViolationException e) {
      // foreign key failed: the winner_id does not exist
      responseObserver.onError(Status.NOT_FOUND
          .withDescription("Winner does not exist")
          .asRuntimeException());
    } catch (Exception e) {
      responseObserver.onError(internal("Could not update tournament", e));
    }
  }

  private static RuntimeException invalid(String message) {
    return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
  }

  private static RuntimeException notFound(long tournamentId) {
    return Status.NOT_FOUND
        .withDescription("Tournament " + tournamentId + " not found")
        .asRuntimeException();
  }

  private static RuntimeException internal(String message, Exception cause) {
    return Status.INTERNAL.withDescription(message).withCause(cause).asRuntimeException();
  }
}
