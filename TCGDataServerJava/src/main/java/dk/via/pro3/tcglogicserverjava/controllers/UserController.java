package dk.via.pro3.tcglogicserverjava.controllers;

import dk.via.pro3.tcglogicserverjava.services.UserDataService;
import dk.via.tcg.grpc.*;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.springframework.dao.DuplicateKeyException;
import org.springframework.grpc.server.service.GrpcService;

// gRPC entry point for user_service.proto. T2 calls this.
// R-16 (Angel): users with a role, for register (UC1) and login (UC2).
@GrpcService
public class UserController extends UserServiceGrpc.UserServiceImplBase {

  private final UserDataService userDataService;

  public UserController(UserDataService userDataService) {
    this.userDataService = userDataService;
  }

  @Override
  public void createUser(CreateUserRequest request,
      StreamObserver<UserResponse> responseObserver) {
    if (request.getUsername().isBlank() || request.getEmail().isBlank()) {
      responseObserver.onError(invalid("Username and email are required"));
      return;
    }
    if (request.getPasswordHash().isBlank()) {
      // T2 always sends a BCrypt hash, never an empty or plain password
      responseObserver.onError(invalid("Password hash is required"));
      return;
    }
    try {
      responseObserver.onNext(userDataService.createUser(
          request.getUsername().trim(), request.getEmail().trim(), request.getPasswordHash()));
      responseObserver.onCompleted();
    } catch (DuplicateKeyException e) {
      // the username or email is taken; the message says which one (UC1 3a)
      responseObserver.onError(Status.ALREADY_EXISTS
          .withDescription(e.getMessage())
          .asRuntimeException());
    } catch (Exception e) {
      responseObserver.onError(internal("Could not create user", e));
    }
  }

  @Override
  public void getUserById(IdRequest request,
      StreamObserver<UserResponse> responseObserver) {
    try {
      // request.getId() is the user id
      userDataService.getUserById(request.getId())
          .ifPresentOrElse(
              user -> {
                responseObserver.onNext(user);
                responseObserver.onCompleted();
              },
              () -> responseObserver.onError(notFound("User " + request.getId() + " not found")));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not load user", e));
    }
  }

  @Override
  public void getUserByUsername(GetUserByUsernameRequest request,
      StreamObserver<UserResponse> responseObserver) {
    if (request.getUsername().isBlank()) {
      responseObserver.onError(invalid("Username is required"));
      return;
    }
    try {
      userDataService.getUserByUsername(request.getUsername().trim())
          .ifPresentOrElse(
              user -> {
                responseObserver.onNext(user);
                responseObserver.onCompleted();
              },
              () -> responseObserver.onError(notFound("User " + request.getUsername() + " not found")));
    } catch (Exception e) {
      responseObserver.onError(internal("Could not load user", e));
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
