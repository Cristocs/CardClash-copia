package dk.via.pro3.tcglogicserverjava.repository;

import dk.via.pro3.tcglogicserverjava.entities.AppUserEntity;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.Optional;

@Repository
public interface UserRepository extends JpaRepository<AppUserEntity, Long> {

  // SELECT * FROM app_user WHERE lower(username) = lower(?)  (login with "Ash" or "ash")
  Optional<AppUserEntity> findByUsernameIgnoreCase(String username);

  boolean existsByUsernameIgnoreCase(String username);

  boolean existsByEmailIgnoreCase(String email);
}
