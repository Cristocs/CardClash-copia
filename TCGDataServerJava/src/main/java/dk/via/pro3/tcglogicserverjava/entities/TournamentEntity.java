package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;

import java.time.Instant;

// One row of the "tournament" table (Swiss: any number of players from 2)
@Entity
@Table(name = "tournament")
public class TournamentEntity {

  @Id
  @GeneratedValue(strategy = GenerationType.IDENTITY)  // the DB numbers the rows
  @Column(name = "id")
  private Long id;

  @Column(name = "name", nullable = false)
  private String name;

  @Column(name = "organizer_id", nullable = false)
  private Long organizerId;

  @Column(name = "format_id", nullable = false)
  private String formatId;                 // "standard"

  @Column(name = "start_time", nullable = false)
  private Instant startTime;

  @Column(name = "max_players", nullable = false)
  private int maxPlayers;                  // any number from 2 (Swiss)

  @Column(name = "status", nullable = false)
  private String status;                   // REGISTRATION | RUNNING | FINISHED

  @Column(name = "winner_id")
  private Long winnerId;                   // null until the final is decided

  @Column(name = "created_at", nullable = false, updatable = false)
  private Instant createdAt;

  protected TournamentEntity() {
    // required by JPA
  }

  // A new tournament always starts in REGISTRATION
  public TournamentEntity(String name, Long organizerId, String formatId,
      Instant startTime, int maxPlayers) {
    this.name = name;
    this.organizerId = organizerId;
    this.formatId = formatId;
    this.startTime = startTime;
    this.maxPlayers = maxPlayers;
    this.status = "REGISTRATION";
    this.createdAt = Instant.now();
  }

  public Long getId() { return id; }
  public String getName() { return name; }
  public Long getOrganizerId() { return organizerId; }
  public String getFormatId() { return formatId; }
  public Instant getStartTime() { return startTime; }
  public int getMaxPlayers() { return maxPlayers; }
  public String getStatus() { return status; }
  public Long getWinnerId() { return winnerId; }
  public Instant getCreatedAt() { return createdAt; }

  public void setStatus(String status) { this.status = status; }
  public void setWinnerId(Long winnerId) { this.winnerId = winnerId; }
}
