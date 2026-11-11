package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;

import java.time.Instant;

// someone offers one of their cards for a listed card
// it only counts as COMPLETED once both users have confirmed the trade
@Entity
@Table(name = "trade")
public class TradeEntity {

  @Id
  @GeneratedValue(strategy = GenerationType.IDENTITY)  // the DB numbers the rows
  @Column(name = "id")
  private Long id;

  @Column(name = "offerer_id", nullable = false)
  private Long offererId;                  // the user making the offer

  @Column(name = "receiver_id", nullable = false)
  private Long receiverId;                 // the owner of the listing

  @Column(name = "status", nullable = false)
  private String status;                   // proposed, cancelled, accepted, declined

  @Column(name = "offerer_confirmed", nullable = false)
  private boolean offererConfirmed;

  @Column(name = "receiver_confirmed", nullable = false)
  private boolean receiverConfirmed;

  @Column(name = "created_at", nullable = false, updatable = false)
  private Instant createdAt;

  @Column(name = "completed_at")
  private Instant completedAt;             // stays empty until both have confirmed

  protected TradeEntity() {
    // required by JPA
  }

  public TradeEntity(Long offererId, Long receiverId) {
    this.offererId = offererId;
    this.receiverId = receiverId;
    this.status = "PROPOSED";
    this.offererConfirmed = false;
    this.receiverConfirmed = false;
    this.createdAt = Instant.now();
  }

  public Long getId() { return id; }
  public Long getOffererId() { return offererId; }
  public Long getReceiverId() { return receiverId; }
  public String getStatus() { return status; }
  public boolean isOffererConfirmed() { return offererConfirmed; }
  public boolean isReceiverConfirmed() { return receiverConfirmed; }
  public Instant getCreatedAt() { return createdAt; }
  public Instant getCompletedAt() { return completedAt; }

  public void setStatus(String status) { this.status = status; }
  public void setOffererConfirmed(boolean confirmed) { this.offererConfirmed = confirmed; }
  public void setReceiverConfirmed(boolean confirmed) { this.receiverConfirmed = confirmed; }
  public void setCompletedAt(Instant completedAt) { this.completedAt = completedAt; }
}