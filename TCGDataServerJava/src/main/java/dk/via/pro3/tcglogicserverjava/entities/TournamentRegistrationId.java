package dk.via.pro3.tcglogicserverjava.entities;

import java.io.Serializable;
import java.util.Objects;

// key of tournament_registration row, which tournament and which user
public class TournamentRegistrationId implements Serializable {

    private Long tournamentId;
    private Long userId;

    protected TournamentRegistrationId(){
        // required by JPA
    }

    public TournamentRegistrationId(Long tournamentId,Long userId){
        this.tournamentId = tournamentId;
        this.userId = userId;

    }

    @Override
    public boolean equals(Object o){
        if(this == o) return true;
        if(!(o instanceof TournamentRegistrationId other)) return false;
        return Objects.equals(tournamentId, other.tournamentId) && Objects.equals(userId, other.userId);
    }

    @Override
    public int hashCode(){
        return Objects.hash(tournamentId,userId);
    }



}
