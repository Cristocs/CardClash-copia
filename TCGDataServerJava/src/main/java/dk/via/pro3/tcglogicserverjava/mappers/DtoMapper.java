package dk.via.pro3.tcglogicserverjava.mappers;

import dk.via.pro3.tcglogicserverjava.entities.*;
import dk.via.tcg.grpc.*;
import java.util.List;

// Turns entities (the database shape) into the gRPC messages sent to T2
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
        // series, set_name, set_id, release_date, card_code, rarity are not in the card table, so they stay ""
        .build();
  }

  public static FormatResponse toFormatResponse(FormatEntity format) {
    return FormatResponse.newBuilder()
        .setName(format.getId())
        .addAllAllowedRegulationMarks(format.getLegalMarks())
        .setDeckSize(format.getDeckSize())
        .setMaxCopies(format.getMaxCopies())
        .setMaxAceSpec(format.getMaxAceSpec())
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
        .setStatus(listing.getStatus())
        .setCreatedAt(listing.getCreatedAt().toString())     // ISO-8601 UTC
        .build();
  }

  // one registration row as a gRPC message, with the players swiss record
  public static RegistrationResponse toRegistrationResponse(TournamentRegistrationEntity registration) {
    return RegistrationResponse.newBuilder()
            .setTournamentId(registration.getTournamentId())
            .setUserId(registration.getUserId())
            .setDeckId(registration.getDeckId())
            .setRegisteredAt(registration.getRegisteredAt().toString())   // ISO-8601 UTC
            .setWins(registration.getWins())
            .setLosses(registration.getLosses())
            .setDraws(registration.getDraws())
            .setWithdrawn(registration.isWithdrawn())
            .build();
  }
  // one trade with both of its cards as a gRPC message. completed_at is only sent once both users confirmed
  public static TradeResponse toTradeResponse(TradeEntity trade, List<TradeItemEntity> items) {
    TradeResponse.Builder builder = TradeResponse.newBuilder()
            .setId(trade.getId())
            .setOffererId(trade.getOffererId())
            .setReceiverId(trade.getReceiverId())
            .setStatus(trade.getStatus())
            .setCreatedAt(trade.getCreatedAt().toString())     // ISO-8601 UTC
            .setOffererConfirmed(trade.isOffererConfirmed())
            .setReceiverConfirmed(trade.isReceiverConfirmed())
            .addAllItems(items.stream().map(DtoMapper::toTradeItemMessage).toList());

    if (trade.getCompletedAt() != null) {
      builder.setCompletedAt(trade.getCompletedAt().toString());
    }
    return builder.build();
  }

  // one card in a trade. listing_id is only sent on the listed card.
  public static TradeItemMessage toTradeItemMessage(TradeItemEntity item) {
    TradeItemMessage.Builder builder = TradeItemMessage.newBuilder()
            .setFromUserId(item.getFromUserId())
            .setCardId(item.getCardId())
            .setQuantity(item.getQuantity());

    if (item.getListingId() != null) {
      builder.setListingId(item.getListingId());
    }
    return builder.build();
  }

  // password_hash goes to T2 for the login check; T2 never sends it on to T1
  public static UserResponse toUserResponse(AppUserEntity user) {
    return UserResponse.newBuilder()
        .setId(user.getId())
        .setUsername(user.getUsername())
        .setEmail(user.getEmail())
        .setPasswordHash(user.getPasswordHash())
        .setCreatedAt(user.getCreatedAt().toString())      // ISO-8601 UTC
        .setRole(user.getRole())
        .build();
  }

  // ── Rounds + matches ──

  // one round with all its pairings, ordered by table number
  public static RoundResponse toRoundResponse(TournamentRoundEntity round, List<TournamentMatchEntity> matches) {
    return RoundResponse.newBuilder()
        .setId(round.getId())
        .setTournamentId(round.getTournamentId())
        .setRoundNumber(round.getRoundNumber())
        .setStatus(round.getStatus())
        .addAllMatches(matches.stream().map(DtoMapper::toMatchResponse).toList())
        .build();
  }

  // player2 and winner are optional in the proto: only set when there is one
  public static MatchResponse toMatchResponse(TournamentMatchEntity match) {
    MatchResponse.Builder builder = MatchResponse.newBuilder()
        .setId(match.getId())
        .setRoundId(match.getRoundId())
        .setTableNumber(match.getTableNumber())
        .setPlayer1Id(match.getPlayer1Id())
        .setPlayer1Wins(match.getPlayer1Wins())
        .setPlayer2Wins(match.getPlayer2Wins())
        .setStatus(match.getStatus());
    if (match.getPlayer2Id() != null) {
      builder.setPlayer2Id(match.getPlayer2Id());
    }
    if (match.getWinnerId() != null) {
      builder.setWinnerId(match.getWinnerId());
    }
    return builder.build();
  }

  // ── Matchmaking ──

  public static AvailabilityResponse toAvailabilityResponse(AvailabilityEntity slot) {
    return AvailabilityResponse.newBuilder()
        .setId(slot.getId())
        .setUserId(slot.getUserId())
        .setFormatId(slot.getFormatId())
        .setStartTime(slot.getStartTime().toString())      // ISO-8601 UTC
        .setEndTime(slot.getEndTime().toString())
        .build();
  }

  // one free slot of another user, with their username so T1 can show who it is
  public static OpponentMessage toOpponentMessage(AvailabilityEntity slot, String username) {
    return OpponentMessage.newBuilder()
        .setUserId(slot.getUserId())
        .setUsername(username)
        .setFormatId(slot.getFormatId())
        .setStartTime(slot.getStartTime().toString())
        .setEndTime(slot.getEndTime().toString())
        .build();
  }

  public static MatchRequestResponse toMatchRequestResponse(MatchRequestEntity request) {
    return MatchRequestResponse.newBuilder()
        .setId(request.getId())
        .setRequesterId(request.getRequesterId())
        .setOpponentId(request.getOpponentId())
        .setFormatId(request.getFormatId())
        .setProposedTime(request.getProposedTime().toString())   // ISO-8601 UTC
        .setStatus(request.getStatus())
        .setCreatedAt(request.getCreatedAt().toString())
        .build();
  }
}
