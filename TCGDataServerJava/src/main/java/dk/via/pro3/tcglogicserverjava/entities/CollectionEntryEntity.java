package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;

// One row of collection_entry = how many copies of one card a user owns
@Entity
@Table(name = "collection_entry")
@IdClass(CollectionEntryId.class)
public class CollectionEntryEntity {

  @Id
  @Column(name = "user_id")
  private Long userId;

  @Id
  @Column(name = "card_id")
  private String cardId;

  @Column(name = "quantity", nullable = false)
  private int quantity;

  protected CollectionEntryEntity() {
    // required by JPA
  }

  public CollectionEntryEntity(Long userId, String cardId, int quantity) {
    this.userId = userId;
    this.cardId = cardId;
    this.quantity = quantity;
  }

  public Long getUserId() { return userId; }
  public String getCardId() { return cardId; }
  public int getQuantity() { return quantity; }
  public void setQuantity(int quantity) { this.quantity = quantity; }
}