package dk.via.pro3.tcglogicserverjava.controllers;

import dk.via.pro3.tcglogicserverjava.services.RegistrationDataService;
import dk.via.pro3.tcglogicserverjava.services.RoundDataService;
import dk.via.pro3.tcglogicserverjava.services.TournamentDataService;
import dk.via.tcg.grpc.*;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.dao.DuplicateKeyException;
import org.springframework.grpc.server.service.GrpcService;

import java.time.Instant;
import java.time.format.DateTimeParseException;
import java.util.Set;

// gRPC entry point for tournament_service.proto. T2 calls this.
// S1-10 (Ania): CreateTournament, GetTournament, ListTournaments, UpdateTournamentStatus.
// S1-11 (Registration) and R-12 (Round + Match, Angel) add their methods to this class.
@GrpcService
public class TournamentController extends TournamentServiceGrpc.TournamentServiceImplBase {

  private static final Set<String> STATUSES = Set.of("REGISTRATION", "RUNNING", "FINISHED");
  private static final int MIN_PLAYERS = 2;  // Swiss: any number of players from 2
  private static final Set<String> ROUND_STATUSES = Set.of("PENDING", "RUNNING", "FINISHED");

  private final TournamentDataService tournamentDataService;
  private final RegistrationDataService registrationDataService;
  private final RoundDataService roundDataService;

  public TournamentController(TournamentDataService tournamentDataService, RegistrationDataService registrationDataService,
      RoundDataService roundDataService) {
    this.tournamentDataService = tournamentDataService;
    this.registrationDataService = registrationDataService;
    this.roundDataService = roundDataService;
  }

  @Override
  public void createTournament(CreateTournamentRequest request,
      StreamObserver<TournamentResponse> responseObserver) {
    if (request.getName().isBlank()) {
      responseObserver.onError(invalid("Name cannot be empty"));
      return;
    }
    if (request.getMaxPlayers() < MIN_PLAYERS) {
      responseObserver.onError(invalid("A tournament needs at least " + MIN_PLAYERS + " players"));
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

  // 11 registration

  @Override
  public void registerPlayer(RegisterPlayerRequest request,
                             StreamObserver<RegistrationResponse> responseObserver) {
    if (request.getTournamentId() <= 0 || request.getUserId() <= 0 || request.getDeckId() <= 0) {
      responseObserver.onError(invalid("Tournament, user and deck ids must be positive"));
      return;
    }
    try {
      responseObserver.onNext(registrationDataService.registerPlayer(
              request.getTournamentId(), request.getUserId(), request.getDeckId()));
      responseObserver.onCompleted();
    } catch (DuplicateKeyException e) {
      // checked before DataIntegrityViolationException, because it is a more specific version of it
      responseObserver.onError(Status.ALREADY_EXISTS
              .withDescription("This user is already registered for the tournament")
              .asRuntimeException());
    } catch (DataIntegrityViolationException e) {
      responseObserver.onError(Status.NOT_FOUND
              .withDescription("Tournament, user or deck does not exist")
              .asRuntimeException());
    } catch (Exception e) {
      responseObserver.onError(internal("Could not register player", e));
    }
  }

  @Override
  public void listRegistrations(IdRequest request,
                                StreamObserver<ListRegistrationsResponse> responseObserver) {
    try {
      // request.getId() is the tournament id
      responseObserver.onNext(registrationDataService.listRegistrations(request.getId()));
      responseObserver.onCompleted();
    } catch (Exception e) {
      responseObserver.onError(internal("Could not load registrations", e));
    }
  }

  //the player leaves the tournament and is not paired in later rounds
  @Override
  public void withdrawPlayer(WithdrawPlayerRequest request,
                             StreamObserver<RegistrationResponse> responseObserver) {
    if (request.getTournamentId() <= 0 || request.getUserId() <= 0) {
      responseObserver.onError(invalid("Tournament and user ids must be positive"));
      return;
    }
    try {
      registrationDataService.withdrawPlayer(request.getTournamentId(), request.getUserId())
              .ifPresentOrElse(
                      registration -> {
                        responseObserver.onNext(registration);
                        responseObserver.onCompleted();
                      },
                      () -> responseObserver.onError(Status.NOT_FOUND
                              .withDescription("This user is not registered for the tournament")
                              .asRuntimeException()));
    } catch (IllegalStateException e) {
      // they already withdrew
      responseObserver.onError(Status.FAILED_PRECONDITION
              .withDescription(e.getMessage())
              .asRuntimeException());
    } catch (Exception e) {
      responseObserver.onError(internal("Could not withdraw player", e));
    }
  }

  // ── R-12 Rounds + matches (Swiss) ──

  // saves a round and its pairings in one transaction. The pairing itself is done in T2.
  @Override
  public void createRound(CreateRoundRequest request,
      StreamObserver<RoundResponse> responseObserver) {
    if (request.getTournamentId() <= 0 || request.getRoundNumber() <= 0) {
      responseObserver.onError(invalid("Tournament id and round number must be positive"));
      return;
    }
    if (request.getMatchesCount() == 0) {
      responseObserver.onError(invalid("A round needs at least one match"));
      return;
    }
    for (CreateMatchMessage match : request.getMatchesList()) {
      if (match.getTableNumber() <= 0) {
        responseObserver.onError(invalid("Table numbers start at 1"));
        return;
      }
      if (match.hasPlayer2Id() && match.getPlayer2Id() == match.getPlayer1Id()) {
        responseObserver.onError(invalid("A player can't play against themselves"));
        return;
      }
    }
    try {
      responseObserver.onNext(roundDataService.createRound(
          request.getTournamentId(), request.getRoundNumber(), request.getMatchesList()));
      responseObserver.onCompleted();
    } catch (DuplicateKeyException e) {
      responseObserver.onError(Status.ALREADY_EXISTS
          .withDescription(e.getMessage())
          .asRuntimeException());
    } catch (IllegalArgumentException e) {
      // a player in the pairings is not registered for this tournament
      responseObserver.onError(invalid(e.getMessage()));
    } catch (DataIntegrityViolationException e) {
      // foreign key or check failed: unknown tournament or user, or the same table twice. Nothing was saved.
      responseObserver.onError(Status.NOT_FOUND
          .withDescription("Tournament or player does not exist")
          .asRuntimeException());
    } catch (Exception e) {
      responseObserver.onError(internal("Could not create round", e));
    }
  }

  @Override
  public void getRounds(IdRequest request,
      StreamObserver<ListRoundsResponse> responseObserver) {
    try {
      // request.getId() is the tournament id
      responseObserver.onNext(roundDataService.getRounds(request.getId()));
      responseObserver.onCompleted();
    } catch (Exception e) {
      responseObserver.onError(internal("Could not load rounds", e));
    }
  }

  @Override
  public void updateRoundStatus(UpdateRoundStatusRequest request,
      StreamObserver<RoundResponse> responseObserver) {
    if (!ROUND_STATUSES.contains(request.getStatus())) {
      responseObserver.onError(invalid("Status must be PENDING, RUNNING or FINISHED"));
      return;
    }
    try {
      roundDataService.updateRoundStatus(request.getRoundId(), request.getStatus())
          .ifPresentOrElse(
              round -> {
                responseObserver.onNext(round);
                responseObserver.onCompleted();
              },
              () -> responseObserver.onError(Status.NOT_FOUND
                  .withDescription("Round " + request.getRoundId() + " not found")
                  .asRuntimeException()));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not update round", e));
    }
  }

  // UC9: one result per match. Both players' records change in the same transaction.
  @Override
  public void updateMatchResult(UpdateMatchResultRequest request,
      StreamObserver<MatchResponse> responseObserver) {
    if (request.getPlayer1Wins() < 0 || request.getPlayer1Wins() > 2
        || request.getPlayer2Wins() < 0 || request.getPlayer2Wins() > 2) {
      responseObserver.onError(invalid("Games won must be between 0 and 2 (best of 3)"));
      return;
    }
    Long winnerId = request.hasWinnerId() ? request.getWinnerId() : null;
    try {
      roundDataService.updateMatchResult(request.getMatchId(),
              request.getPlayer1Wins(), request.getPlayer2Wins(), winnerId)
          .ifPresentOrElse(
              match -> {
                responseObserver.onNext(match);
                responseObserver.onCompleted();
              },
              () -> responseObserver.onError(Status.NOT_FOUND
                  .withDescription("Match " + request.getMatchId() + " not found")
                  .asRuntimeException()));
    } catch (IllegalStateException e) {
      // a bye, or the result was already entered
      responseObserver.onError(Status.FAILED_PRECONDITION
          .withDescription(e.getMessage())
          .asRuntimeException());
    } catch (IllegalArgumentException e) {
      // the winner is not one of the two players
      responseObserver.onError(invalid(e.getMessage()));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not save match result", e));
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
