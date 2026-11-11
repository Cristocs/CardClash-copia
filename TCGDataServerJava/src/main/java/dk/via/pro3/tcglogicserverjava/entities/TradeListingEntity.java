package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;

import java.time.Instant;

// One row of the "trade_listing" table: a user puts a card up for trade (UC13).
// No value and no HAVE/WANT: trading is card for card.
@Entity
@Table(name = "trade_listing")
public class TradeListingEntity {

  @Id
  @GeneratedValue(strategy = GenerationType.IDENTITY)  // the DB numbers the rows
  @Column(name = "id")
  private Long id;

  @Column(name = "user_id", nullable = false)
  private Long userId;

  @Column(name = "card_id", nullable = false)
  private String cardId;                   // "me5-48"

  @Column(name = "quantity", nullable = false)
  private int quantity;

  @Column(name = "status", nullable = false)
  private String status;                   // OPEN | CLOSED

  @Column(name = "created_at", nullable = false, updatable = false)
  private Instant createdAt;

  protected TradeListingEntity() {
    // required by JPA
  }

  // A new listing always starts OPEN
  public TradeListingEntity(Long userId, String cardId, int quantity) {
    this.userId = userId;
    this.cardId = cardId;
    this.quantity = quantity;
    this.status = "OPEN";
    this.createdAt = Instant.now();
  }

  public Long getId() { return id; }
  public Long getUserId() { return userId; }
  public String getCardId() { return cardId; }
  public int getQuantity() { return quantity; }
  public String getStatus() { return status; }
  public Instant getCreatedAt() { return createdAt; }

  // UC14: the owner can change the card and the quantity while the listing is OPEN
  public void setCardId(String cardId) { this.cardId = cardId; }
  public void setQuantity(int quantity) { this.quantity = quantity; }
  public void setStatus(String status) { this.status = status; }
}