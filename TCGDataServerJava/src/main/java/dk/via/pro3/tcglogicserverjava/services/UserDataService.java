package dk.via.pro3.tcglogicserverjava.services;

import dk.via.pro3.tcglogicserverjava.entities.AppUserEntity;
import dk.via.pro3.tcglogicserverjava.mappers.DtoMapper;
import dk.via.pro3.tcglogicserverjava.repository.UserRepository;
import dk.via.tcg.grpc.UserResponse;
import org.springframework.dao.DuplicateKeyException;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.Optional;

// Reads/writes app_user. Hashing the password and checking it at login happen in T2.
@Service
@Transactional(readOnly = true)
public class UserDataService {

  private final UserRepository userRepository;

  public UserDataService(UserRepository userRepository) {
    this.userRepository = userRepository;
  }

  // throws DuplicateKeyException if the username or the email is already taken (UC1 3a)
  @Transactional
  public UserResponse createUser(String username, String email, String passwordHash) {
    if (userRepository.existsByUsernameIgnoreCase(username)) {
      throw new DuplicateKeyException("The username " + username + " is already taken");
    }
    if (userRepository.existsByEmailIgnoreCase(email)) {
      throw new DuplicateKeyException("The email " + email + " is already in use");
    }
    return DtoMapper.toUserResponse(userRepository.saveAndFlush(
        new AppUserEntity(username, email, passwordHash)));
  }

  public Optional<UserResponse> getUserById(long id) {
    return userRepository.findById(id).map(DtoMapper::toUserResponse);
  }

  public Optional<UserResponse> getUserByUsername(String username) {
    return userRepository.findByUsernameIgnoreCase(username).map(DtoMapper::toUserResponse);
  }
}
