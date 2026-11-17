package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.*;

import java.time.Instant;

// One row of the "availability" table: a time slot when a user wants to play a format casually (UC11)
@Entity
@Table(name = "availability")
public class AvailabilityEntity {

  @Id
  @GeneratedValue(strategy = GenerationType.IDENTITY)  // the DB numbers the rows
  @Column(name = "id")
  private Long id;

  @Column(name = "user_id", nullable = false)
  private Long userId;

  @Column(name = "format_id", nullable = false)
  private String formatId;                 // "standard"

  @Column(name = "start_time", nullable = false)
  private Instant startTime;

  @Column(name = "end_time", nullable = false)
  private Instant endTime;                 // always after start_time (check in the DB)

  protected AvailabilityEntity() {
    // required by JPA
  }

  public AvailabilityEntity(Long userId, String formatId, Instant startTime, Instant endTime) {
    this.userId = userId;
    this.formatId = formatId;
    this.startTime = startTime;
    this.endTime = endTime;
  }

  public Long getId() { return id; }
  public Long getUserId() { return userId; }
  public String getFormatId() { return formatId; }
  public Instant getStartTime() { return startTime; }
  public Instant getEndTime() { return endTime; }
}
