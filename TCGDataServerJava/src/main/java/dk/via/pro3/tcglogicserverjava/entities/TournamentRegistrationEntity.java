package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;
import java.time.Instant;

//one user is signed up for one tournament with the deck they gonna play
@Entity
@Table(name = "tournament_registration")
@IdClass(TournamentRegistrationId.class)
public class TournamentRegistrationEntity {

    @Id
    @Column(name = "tournament_id")
    private Long tournamentId;

    @Id
    @Column (name = "user_id")
    private Long userId;

    @Column(name = "deck_id", nullable = false)
    private Long deckId;

    @Column (name = "seed")
    private Integer seed;  // null until admin sets the seeds

    @Column(name = "eliminated_in_round")
    private Integer eliminatedInRound;

    @Column(name = "registered_at", nullable = false, updatable = false)
    private Instant registeredAt;

    protected TournamentRegistrationEntity(){
        //required by JPA
    }

    public TournamentRegistrationEntity(Long tournamentId, Long userId, Long deckId){
        this.tournamentId = tournamentId;
        this.userId = userId;
        this.deckId = deckId;
        this.registeredAt = Instant.now();
    }

    public Long getTournamentId(){
        return tournamentId;
    }

    public Long getUserId(){
        return userId;
    }

    public Long getDeckId(){
        return deckId;
    }

    public Integer getSeed(){
        return seed;
    }

    public Integer getEliminatedInRound(){
        return eliminatedInRound;
    }

    public Instant getRegisteredAt(){
        return registeredAt;
    }

    public void setSeed(Integer seed){
        this.seed = seed;

    }


}
