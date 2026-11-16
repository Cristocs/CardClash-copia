package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import org.hibernate.annotations.JdbcTypeCode;
import org.hibernate.type.SqlTypes;

import java.util.ArrayList;
import java.util.List;

// One row of the "format" table, e.g. "standard"
@Entity
@Table(name = "format")
public class FormatEntity {

  @Id
  @Column(name = "id")
  private String id;                       // "standard"

  @Column(name = "deck_size", nullable = false)
  private int deckSize;                    // 60

  @Column(name = "max_copies", nullable = false)
  private int maxCopies;                   // 4

  @Column(name = "max_ace_spec", nullable = false)
  private int maxAceSpec;                  // 1

  @JdbcTypeCode(SqlTypes.ARRAY)            // text[] in Postgres
  @Column(name = "legal_marks", nullable = false)
  private List<String> legalMarks = new ArrayList<>();  // {H,I,J}

  protected FormatEntity() {
    // required by JPA
  }

  // UC3: a new format made by an admin. game_id is not mapped, the DB default ('pokemon') fills it in.
  public FormatEntity(String id, int deckSize, int maxCopies, int maxAceSpec, List<String> legalMarks) {
    this.id = id;
    this.deckSize = deckSize;
    this.maxCopies = maxCopies;
    this.maxAceSpec = maxAceSpec;
    this.legalMarks = new ArrayList<>(legalMarks);
  }

  public String getId() { return id; }
  public int getDeckSize() { return deckSize; }
  public int getMaxCopies() { return maxCopies; }
  public int getMaxAceSpec() { return maxAceSpec; }
  public List<String> getLegalMarks() { return legalMarks; }

  // UC3 edit: everything except the id can change
  public void setDeckSize(int deckSize) { this.deckSize = deckSize; }
  public void setMaxCopies(int maxCopies) { this.maxCopies = maxCopies; }
  public void setMaxAceSpec(int maxAceSpec) { this.maxAceSpec = maxAceSpec; }
  public void setLegalMarks(List<String> legalMarks) { this.legalMarks = new ArrayList<>(legalMarks); }
}
