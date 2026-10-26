package dk.via.pro3.tcglogicserverjava.services;

import dk.via.tcg.grpc.CardResponse;
import dk.via.tcg.grpc.FormatResponse;
import org.springframework.stereotype.Service;

import java.util.List;
import java.util.Map;
import java.util.Objects;
import java.util.Optional;

@Service
public class CardDataService {

  // PoC card data based on the team's JSON catalogue.
  // Regulation marks are temporary test values. Replaced by the database in ticket #5.
  private static final Map<String, CardResponse> CARDS = Map.of(
      "me5-48", card("me5-48", "Mega Darkrai ex", "Pokémon", List.of("Basic", "MEGA", "ex"), "I",
          "Mega Evolution", "Pitch Black", "PBL", "me5", "2026-07-17", "48", "PBL 48", "Double Rare"),

      "me5-101", card("me5-101", "Mega Darkrai ex", "Pokémon", List.of("Basic", "MEGA", "ex"), "I",
          "Mega Evolution", "Pitch Black", "PBL", "me5", "2026-07-17", "101", "PBL 101", "Ultra Rare"),

      "sve-7", card("sve-7", "Basic Darkness Energy", "Energy", List.of("Basic"), "",   // no mark
          "Scarlet & Violet", "Scarlet & Violet Energies", "SVE", "sve", "2023-03-31", "7", "SVE 7", "Common"),

      "sv5-153", card("sv5-153", "Master Ball", "Trainer", List.of("Item", "ACE SPEC"), "H",
          "Scarlet & Violet", "Temporal Forces", "TEF", "sv5", "2024-03-22", "153", "TEF 153", "ACE SPEC Rare"),

      "sv8pt5-116", card("sv8pt5-116", "Max Rod", "Trainer", List.of("Item", "ACE SPEC"), "H",
          "Scarlet & Violet", "Prismatic Evolutions", "PRE", "sv8pt5", "2025-01-17", "116", "PRE 116", "ACE SPEC Rare"),

      "sv1-166", card("sv1-166", "Arven", "Trainer", List.of("Supporter"), "G",
          "Scarlet & Violet", "Scarlet & Violet", "SVI", "sv1", "2023-03-31", "166", "SVI 166", "Uncommon")
  );

  public List<CardResponse> getCardsByIds(List<String> ids) {
    return ids.stream()
        .distinct()
        .map(CARDS::get)            // null if the id doesn't exist
        .filter(Objects::nonNull)   // unknown ids are left out, T2 reports UNKNOWN_CARD
        .toList();
  }

  public Optional<FormatResponse> getFormat(String name) {
    if (!"standard".equalsIgnoreCase(name)) {
      return Optional.empty();        // controller turns this into NOT_FOUND
    }
    return Optional.of(FormatResponse.newBuilder()
        .setName("Standard")
        .addAllAllowedRegulationMarks(List.of("H", "I", "J"))
        .build());
  }

  // ── helper: builds a proto message, so the map above stays readable ──
  private static CardResponse card(String id, String name, String supertype, List<String> subtypes,
      String regulationMark, String series, String setName, String setCode,
      String setId, String releaseDate, String number, String cardCode,
      String rarity) {
    return CardResponse.newBuilder()
        .setId(id)
        .setName(name)
        .setSupertype(supertype)
        .addAllSubtypes(subtypes)
        .setRegulationMark(regulationMark)  // proto strings can't be null, "" = no mark
        .setSeries(series)
        .setSetName(setName)
        .setSetCode(setCode)
        .setSetId(setId)
        .setReleaseDate(releaseDate)
        .setNumber(number)
        .setCardCode(cardCode)
        .setRarity(rarity)
        .build();
  }
}