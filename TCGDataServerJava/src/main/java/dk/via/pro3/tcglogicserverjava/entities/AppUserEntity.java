package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;

import java.time.Instant;

// One row of the "app_user" table: the one identity used for tournaments, casual games and trading (UC1)
@Entity
@Table(name = "app_user")
public class AppUserEntity {

  @Id
  @GeneratedValue(strategy = GenerationType.IDENTITY)  // the DB numbers the rows
  @Column(name = "id")
  private Long id;

  @Column(name = "username", nullable = false)
  private String username;

  @Column(name = "email", nullable = false)
  private String email;

  @Column(name = "password_hash", nullable = false)
  private String passwordHash;             // BCrypt hash made by T2, never a plain password

  @Column(name = "role", nullable = false)
  private String role;                     // USER | ADMIN

  @Column(name = "created_at", nullable = false, updatable = false)
  private Instant createdAt;

  protected AppUserEntity() {
    // required by JPA
  }

  // New users are always USER. Admins are set directly in the database.
  public AppUserEntity(String username, String email, String passwordHash) {
    this.username = username;
    this.email = email;
    this.passwordHash = passwordHash;
    this.role = "USER";
    this.createdAt = Instant.now();
  }

  public Long getId() { return id; }
  public String getUsername() { return username; }
  public String getEmail() { return email; }
  public String getPasswordHash() { return passwordHash; }
  public String getRole() { return role; }
  public Instant getCreatedAt() { return createdAt; }
}
