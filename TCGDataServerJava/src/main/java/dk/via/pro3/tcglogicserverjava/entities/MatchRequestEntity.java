package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;

import java.time.Instant;

// One row of the "match_request" table: one user asks another for a casual game (UC12)
@Entity
@Table(name = "match_request")
public class MatchRequestEntity {

  @Id
  @GeneratedValue(strategy = GenerationType.IDENTITY)  // the DB numbers the rows
  @Column(name = "id")
  private Long id;

  @Column(name = "requester_id", nullable = false)
  private Long requesterId;

  @Column(name = "opponent_id", nullable = false)
  private Long opponentId;

  @Column(name = "format_id", nullable = false)
  private String formatId;

  @Column(name = "proposed_time", nullable = false)
  private Instant proposedTime;

  @Column(name = "status", nullable = false)
  private String status;                   // PENDING | ACCEPTED | DECLINED | CANCELLED

  @Column(name = "created_at", nullable = false, updatable = false)
  private Instant createdAt;

  protected MatchRequestEntity() {
    // required by JPA
  }

  // A new request always waits for the opponent's answer
  public MatchRequestEntity(Long requesterId, Long opponentId, String formatId, Instant proposedTime) {
    this.requesterId = requesterId;
    this.opponentId = opponentId;
    this.formatId = formatId;
    this.proposedTime = proposedTime;
    this.status = "PENDING";
    this.createdAt = Instant.now();
  }

  public Long getId() { return id; }
  public Long getRequesterId() { return requesterId; }
  public Long getOpponentId() { return opponentId; }
  public String getFormatId() { return formatId; }
  public Instant getProposedTime() { return proposedTime; }
  public String getStatus() { return status; }
  public Instant getCreatedAt() { return createdAt; }

  public void setStatus(String status) { this.status = status; }
}
