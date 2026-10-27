package dk.via.pro3.tcglogicserverjava.entities;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import org.hibernate.annotations.JdbcTypeCode;
import org.hibernate.type.SqlTypes;

import java.util.ArrayList;
import java.util.List;

// One row of the "card" table = one printing of a card (me5-48 and me5-101 are two rows)
@Entity
@Table(name = "card")
public class CardEntity {

  @Id
  @Column(name = "id")
  private String id;                       // "me5-48"

  @Column(name = "name", nullable = false)
  private String name;                     // "Mega Darkrai ex"

  @Column(name = "supertype", nullable = false)
  private String supertype;                // "Pokémon" | "Trainer" | "Energy"

  @JdbcTypeCode(SqlTypes.ARRAY)            // text[] in Postgres
  @Column(name = "subtypes", nullable = false)
  private List<String> subtypes = new ArrayList<>();

  @JdbcTypeCode(SqlTypes.CHAR)             // char(1), null for Basic Energy
  @Column(name = "regulation_mark", length = 1)
  private String regulationMark;

  @Column(name = "set_code", nullable = false)
  private String setCode;

  @Column(name = "number", nullable = false)
  private String number;

  protected CardEntity() {
    // required by JPA
  }

  public String getId() { return id; }
  public String getName() { return name; }
  public String getSupertype() { return supertype; }
  public List<String> getSubtypes() { return subtypes; }
  public String getRegulationMark() { return regulationMark; }
  public String getSetCode() { return setCode; }
  public String getNumber() { return number; }
}
