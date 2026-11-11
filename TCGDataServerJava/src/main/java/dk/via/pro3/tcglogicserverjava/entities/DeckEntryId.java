package dk.via.pro3.tcglogicserverjava.entities;

import java.io.Serializable;
import java.util.Objects;

// The key of a deck_entry row: which deck + which card
public class DeckEntryId implements Serializable {

    private Long deckId;
    private String cardId;

    protected DeckEntryId() {
        // required by JPA
    }

    public DeckEntryId(Long deckId, String cardId) {
        this.deckId = deckId;
        this.cardId = cardId;
    }

    @Override
    public boolean equals(Object o) {
        if (this == o) return true;
        if (!(o instanceof DeckEntryId other)) return false;
        return Objects.equals(deckId, other.deckId) && Objects.equals(cardId, other.cardId);
    }

    @Override
    public int hashCode() {
        return Objects.hash(deckId, cardId);
    }
}