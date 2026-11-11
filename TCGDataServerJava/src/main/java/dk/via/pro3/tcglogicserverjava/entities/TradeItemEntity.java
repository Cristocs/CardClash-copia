package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;

// a card that moves from one user to the other in a trade.
// a trade has two of these, the listed card and the card offered for it
@Entity
@Table(name = "trade_item")
public class TradeItemEntity {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    @Column(name = "id")
    private Long id;

    @Column(name = "trade_id", nullable = false)
    private Long tradeId;

    @Column(name = "from_user_id", nullable = false)
    private Long fromUserId;                 // who gives this card away

    @Column(name = "card_id", nullable = false)
    private String cardId;

    @Column(name = "listing_id")
    private Long listingId;                  // only set on the listed card empty on offer

    @Column(name = "quantity", nullable = false)
    private int quantity;

    protected TradeItemEntity() {
        // required by jpa
    }

    public TradeItemEntity(Long tradeId, Long fromUserId, String cardId, Long listingId, int quantity) {
        this.tradeId = tradeId;
        this.fromUserId = fromUserId;
        this.cardId = cardId;
        this.listingId = listingId;
        this.quantity = quantity;
    }

    public Long getId() { return id; }
    public Long getTradeId() { return tradeId; }
    public Long getFromUserId() { return fromUserId; }
    public String getCardId() { return cardId; }
    public Long getListingId() { return listingId; }
    public int getQuantity() { return quantity; }
}