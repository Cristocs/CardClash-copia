package dk.via.pro3.tcglogicserverjava.entities;

import java.io.Serializable;
import java.util.Objects;

// The "key" of a collection row: which user + which card
public class CollectionEntryId implements Serializable {

  private Long userId;
  private String cardId;

  protected CollectionEntryId() {
    // required by JPA
  }

  public CollectionEntryId(Long userId, String cardId) {
    this.userId = userId;
    this.cardId = cardId;
  }

  // Two keys are equal if they have the same user AND the same card
  @Override
  public boolean equals(Object o) {
    if (this == o) return true;
    if (!(o instanceof CollectionEntryId other)) return false;
    return Objects.equals(userId, other.userId) && Objects.equals(cardId, other.cardId);
  }

  @Override
  public int hashCode() {
    return Objects.hash(userId, cardId);
  }
}