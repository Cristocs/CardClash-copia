package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;
import java.time.Instant;

// one user signed up for one tournament with the deck they are going to play
// Swiss - everyone plays every round, so instead of a seed or the round they were knocked out in,
// we keep their record and whether they withdrew.
@Entity
@Table(name = "tournament_registration")
@IdClass(TournamentRegistrationId.class)
public class TournamentRegistrationEntity {

    @Id
    @Column(name = "tournament_id")
    private Long tournamentId;

    @Id
    @Column(name = "user_id")
    private Long userId;

    @Column(name = "deck_id", nullable = false)
    private Long deckId;

    @Column(name = "wins", nullable = false)
    private int wins;                  // a bye counts as a win

    @Column(name = "losses", nullable = false)
    private int losses;

    @Column(name = "draws", nullable = false)
    private int draws;

    @Column(name = "withdrawn", nullable = false)
    private boolean withdrawn;         // true once they leave, so they are not paired again

    @Column(name = "registered_at", nullable = false, updatable = false)
    private Instant registeredAt;

    protected TournamentRegistrationEntity() {
        // required by jpa
    }

    // new registration starts with a clean record
    public TournamentRegistrationEntity(Long tournamentId, Long userId, Long deckId) {
        this.tournamentId = tournamentId;
        this.userId = userId;
        this.deckId = deckId;
        this.wins = 0;
        this.losses = 0;
        this.draws = 0;
        this.withdrawn = false;
        this.registeredAt = Instant.now();
    }

    public Long getTournamentId() { return tournamentId; }
    public Long getUserId() { return userId; }
    public Long getDeckId() { return deckId; }
    public int getWins() { return wins; }
    public int getLosses() { return losses; }
    public int getDraws() { return draws; }
    public boolean isWithdrawn() { return withdrawn; }
    public Instant getRegisteredAt() { return registeredAt; }

    // results update these when a match is confirmed
    public void setWins(int wins) { this.wins = wins; }
    public void setLosses(int losses) { this.losses = losses; }
    public void setDraws(int draws) { this.draws = draws; }
    public void setWithdrawn(boolean withdrawn) { this.withdrawn = withdrawn; }
}