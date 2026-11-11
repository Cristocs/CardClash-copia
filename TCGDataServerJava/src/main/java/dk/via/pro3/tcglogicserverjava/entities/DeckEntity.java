package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;

import java.time.Instant;

// One row of the "deck" table. The cards are in deck_entry.
@Entity
@Table(name = "deck")
public class DeckEntity {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)  // the DB numbers the rows
    @Column(name = "id")
    private Long id;

    @Column(name = "owner_id", nullable = false)
    private Long ownerId;

    @Column(name = "name", nullable = false)
    private String name;

    @Column(name = "format_id", nullable = false)
    private String formatId;                 // "standard"

    @Column(name = "created_at", nullable = false, updatable = false)
    private Instant createdAt;

    protected DeckEntity() {
        // required by JPA
    }

    public DeckEntity(Long ownerId, String name, String formatId) {
        this.ownerId = ownerId;
        this.name = name;
        this.formatId = formatId;
        this.createdAt = Instant.now();
    }

    public Long getId() { return id; }
    public Long getOwnerId() { return ownerId; }
    public String getName() { return name; }
    public String getFormatId() { return formatId; }
    public Instant getCreatedAt() { return createdAt; }
}