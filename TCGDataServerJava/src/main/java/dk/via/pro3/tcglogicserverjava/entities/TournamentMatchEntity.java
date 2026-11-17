package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;

// One row of the "tournament_match" table. Best of 3.
// No player 2 = a bye: status BYE and player 1 is the winner.
@Entity
@Table(name = "tournament_match")
public class TournamentMatchEntity {

  @Id
  @GeneratedValue(strategy = GenerationType.IDENTITY)  // the DB numbers the rows
  @Column(name = "id")
  private Long id;

  @Column(name = "round_id", nullable = false)
  private Long roundId;

  @Column(name = "table_number", nullable = false)
  private int tableNumber;

  @Column(name = "player1_id", nullable = false)
  private Long player1Id;

  @Column(name = "player2_id")
  private Long player2Id;                  // null = bye

  @Column(name = "player1_wins", nullable = false)
  private int player1Wins;                 // games won, 0-2

  @Column(name = "player2_wins", nullable = false)
  private int player2Wins;

  @Column(name = "winner_id")
  private Long winnerId;                   // null = draw or not played yet

  @Column(name = "status", nullable = false)
  private String status;                   // PENDING | BYE | FINISHED

  protected TournamentMatchEntity() {
    // required by JPA
  }

  // A normal match waits for its result; a bye is decided straight away
  public TournamentMatchEntity(Long roundId, int tableNumber, Long player1Id, Long player2Id) {
    this.roundId = roundId;
    this.tableNumber = tableNumber;
    this.player1Id = player1Id;
    this.player2Id = player2Id;
    this.player1Wins = 0;
    this.player2Wins = 0;
    if (player2Id == null) {
      this.status = "BYE";
      this.winnerId = player1Id;
    } else {
      this.status = "PENDING";
      this.winnerId = null;
    }
  }

  public Long getId() { return id; }
  public Long getRoundId() { return roundId; }
  public int getTableNumber() { return tableNumber; }
  public Long getPlayer1Id() { return player1Id; }
  public Long getPlayer2Id() { return player2Id; }
  public int getPlayer1Wins() { return player1Wins; }
  public int getPlayer2Wins() { return player2Wins; }
  public Long getWinnerId() { return winnerId; }
  public String getStatus() { return status; }

  public boolean isBye() { return player2Id == null; }

  // UC9: the result is entered once, then the match is FINISHED
  public void setResult(int player1Wins, int player2Wins, Long winnerId) {
    this.player1Wins = player1Wins;
    this.player2Wins = player2Wins;
    this.winnerId = winnerId;
    this.status = "FINISHED";
  }
}
