package dk.via.pro3.tcglogicserverjava.mappers;

import dk.via.pro3.tcglogicserverjava.entities.*;
import dk.via.tcg.grpc.*;
import java.util.List;

// Entity (database shape) -> DTO (gRPC message sent to T2)
public final class DtoMapper {

  private DtoMapper() {
    // static helpers only
  }

  public static CardResponse toCardResponse(CardEntity card) {
    return CardResponse.newBuilder()
        .setId(card.getId())
        .setName(card.getName())
        .setSupertype(card.getSupertype())
        .addAllSubtypes(card.getSubtypes())
        // proto strings can't be null (setX(null) throws), "" means "no mark"; T2 turns "" back into null
        .setRegulationMark(card.getRegulationMark() == null ? "" : card.getRegulationMark().trim())
        .setSetCode(card.getSetCode())
        .setNumber(card.getNumber())
        // series, set_name, set_id, release_date, card_code, rarity are not in the card table -> left as ""
        .build();
  }

  public static FormatResponse toFormatResponse(FormatEntity format) {
    return FormatResponse.newBuilder()
        .setName(format.getId())
        .addAllAllowedRegulationMarks(format.getLegalMarks())
        // deck_size, max_copies, max_ace_spec exist in the DB but not in the proto yet
        .build();
  }

  public static CollectionEntryMessage toCollectionEntryMessage(CollectionEntryEntity entry) {
    return CollectionEntryMessage.newBuilder()
        .setUserId(entry.getUserId())
        .setCardId(entry.getCardId())
        .setQuantity(entry.getQuantity())
        .build();
  }

  public static TournamentResponse toTournamentResponse(TournamentEntity tournament) {
    TournamentResponse.Builder builder = TournamentResponse.newBuilder()
        .setId(tournament.getId())
        .setName(tournament.getName())
        .setOrganizerId(tournament.getOrganizerId())
        .setFormatId(tournament.getFormatId())
        .setStartTime(tournament.getStartTime().toString())   // ISO-8601 UTC
        .setMaxPlayers(tournament.getMaxPlayers())
        .setStatus(tournament.getStatus())
        .setCreatedAt(tournament.getCreatedAt().toString());
    // winner_id is optional in the proto: only set it when there is a winner
    if (tournament.getWinnerId() != null) {
      builder.setWinnerId(tournament.getWinnerId());
    }
    return builder.build();
  }

  // deck row, card lines into one message
  public static DeckResponse toDeckResponse(DeckEntity deck, List<DeckEntryEntity> entries) {
    return DeckResponse.newBuilder()
            .setId(deck.getId())
            .setOwnerId(deck.getOwnerId())
            .setName(deck.getName())
            .setFormatId(deck.getFormatId())
            .addAllEntries(entries.stream()
                    .map(e -> DeckEntryMessage.newBuilder()
                            .setCardId(e.getCardId())
                            .setQuantity(e.getQuantity())
                            .build())
                    .toList())
            .setCreatedAt(deck.getCreatedAt().toString())   // ISO-8601 UTC, e.g. 2026-11-09T19:30:00Z
            .build();
  }

  public static ListingResponse toListingResponse(TradeListingEntity listing) {
    return ListingResponse.newBuilder()
        .setId(listing.getId())
        .setUserId(listing.getUserId())
        .setCardId(listing.getCardId())
        .setQuantity(listing.getQuantity())
        .setValue(listing.getValue().toPlainString())        // money as text: "12.50"
        .setType(listing.getType())
        .setStatus(listing.getStatus())
        .setCreatedAt(listing.getCreatedAt().toString())     // ISO-8601 UTC
        .build();
  }
  // one registration row a gRPC message, then seed and eliminate round are only set when they have a value
  public static RegistrationResponse toRegistrationResponse(TournamentRegistrationEntity registration){
    RegistrationResponse.Builder builder = RegistrationResponse.newBuilder()
            .setTournamentId(registration.getTournamentId())
            .setUserId(registration.getUserId())
            .setDeckId((registration.getDeckId()))
            .setRegisteredAt(registration.getRegisteredAt().toString());

    if(registration.getSeed() != null){
      builder.setSeed(registration.getSeed());
    }

    if(registration.getEliminatedInRound() != null){
      builder.setEliminatedInRound(registration.getEliminatedInRound());
    }
    return builder.build();
  }
}
