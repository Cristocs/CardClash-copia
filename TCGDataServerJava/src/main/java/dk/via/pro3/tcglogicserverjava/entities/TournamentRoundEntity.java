package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;

// One row of the "tournament_round" table. Shown as "Round 1", "Round 2"...
@Entity
@Table(name = "tournament_round")
public class TournamentRoundEntity {

  @Id
  @GeneratedValue(strategy = GenerationType.IDENTITY)  // the DB numbers the rows
  @Column(name = "id")
  private Long id;

  @Column(name = "tournament_id", nullable = false)
  private Long tournamentId;

  @Column(name = "round_number", nullable = false)
  private int roundNumber;

  @Column(name = "status", nullable = false)
  private String status;                   // PENDING | RUNNING | FINISHED

  protected TournamentRoundEntity() {
    // required by JPA
  }

  // A round is saved when it starts, so it starts as RUNNING
  public TournamentRoundEntity(Long tournamentId, int roundNumber) {
    this.tournamentId = tournamentId;
    this.roundNumber = roundNumber;
    this.status = "RUNNING";
  }

  public Long getId() { return id; }
  public Long getTournamentId() { return tournamentId; }
  public int getRoundNumber() { return roundNumber; }
  public String getStatus() { return status; }

  public void setStatus(String status) { this.status = status; }
}
