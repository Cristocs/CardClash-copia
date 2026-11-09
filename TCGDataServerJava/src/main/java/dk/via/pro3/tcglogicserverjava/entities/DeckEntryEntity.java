package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;

// One card line in a deck: "4 x me5-48"
@Entity
@Table(name = "deck_entry")
@IdClass(DeckEntryId.class)
public class DeckEntryEntity {

    @Id
    @Column(name = "deck_id")
    private Long deckId;

    @Id
    @Column(name = "card_id")
    private String cardId;

    @Column(name = "quantity", nullable = false)
    private int quantity;

    protected DeckEntryEntity() {
        // required by JPA
    }

    public DeckEntryEntity(Long deckId, String cardId, int quantity) {
        this.deckId = deckId;
        this.cardId = cardId;
        this.quantity = quantity;
    }

    public Long getDeckId() { return deckId; }
    public String getCardId() { return cardId; }
    public int getQuantity() { return quantity; }
}