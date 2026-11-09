package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;

import java.math.BigDecimal;
import java.time.Instant;

// One row of the "trade_listing" table: a user offers (HAVE) or looks for (WANT) a card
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

  @Column(name = "value", nullable = false, precision = 10, scale = 2)
  private BigDecimal value;                // money: BigDecimal, never double

  @Column(name = "type", nullable = false)
  private String type;                     // HAVE | WANT

  @Column(name = "status", nullable = false)
  private String status;                   // OPEN | CLOSED

  @Column(name = "created_at", nullable = false, updatable = false)
  private Instant createdAt;

  protected TradeListingEntity() {
    // required by JPA
  }

  // A new listing always starts OPEN
  public TradeListingEntity(Long userId, String cardId, int quantity, BigDecimal value, String type) {
    this.userId = userId;
    this.cardId = cardId;
    this.quantity = quantity;
    this.value = value;
    this.type = type;
    this.status = "OPEN";
    this.createdAt = Instant.now();
  }

  public Long getId() { return id; }
  public Long getUserId() { return userId; }
  public String getCardId() { return cardId; }
  public int getQuantity() { return quantity; }
  public BigDecimal getValue() { return value; }
  public String getType() { return type; }
  public String getStatus() { return status; }
  public Instant getCreatedAt() { return createdAt; }

  public void setStatus(String status) { this.status = status; }
}