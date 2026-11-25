package dk.via.pro3.tcglogicserverjava.services;

import dk.via.pro3.tcglogicserverjava.entities.TradeEntity;
import dk.via.pro3.tcglogicserverjava.entities.TradeItemEntity;
import dk.via.pro3.tcglogicserverjava.entities.TradeListingEntity;
import dk.via.pro3.tcglogicserverjava.mappers.DtoMapper;
import dk.via.pro3.tcglogicserverjava.repository.TradeItemRepository;
import dk.via.pro3.tcglogicserverjava.repository.TradeListingRepository;
import dk.via.pro3.tcglogicserverjava.repository.TradeRepository;
import dk.via.tcg.grpc.ListListingsResponse;
import dk.via.tcg.grpc.ListTradesResponse;
import dk.via.tcg.grpc.ListingResponse;
import dk.via.tcg.grpc.TradeItemMessage;
import dk.via.tcg.grpc.TradeResponse;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Instant;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;

// Reads/writes the trading tables and maps rows to gRPC messages, rules are in t2
// Listings: S1-13 (Cristo) Trades: R-14 (Claudiu).
@Service
@Transactional(readOnly = true)
public class TradeDataService {

  private final TradeListingRepository listingRepository;
  private final TradeRepository tradeRepository;
  private final TradeItemRepository tradeItemRepository;

  public TradeDataService(TradeListingRepository listingRepository,
                          TradeRepository tradeRepository,
                          TradeItemRepository tradeItemRepository) {
    this.listingRepository = listingRepository;
    this.tradeRepository = tradeRepository;
    this.tradeItemRepository = tradeItemRepository;
  }

  // ── Listings ──

  @Transactional
  public ListingResponse createListing(long userId, String cardId, int quantity) {
    TradeListingEntity listing = new TradeListingEntity(userId, cardId, quantity);
    // saveAndFlush: if the user or card does not exist, it fails here (not later)
    return DtoMapper.toListingResponse(listingRepository.saveAndFlush(listing));
  }

  // cardId == null means "every card"
  public ListListingsResponse listOpenListings(String cardId) {
    List<TradeListingEntity> open = cardId == null
            ? listingRepository.findByStatusOrderByCreatedAtDesc("OPEN")
            : listingRepository.findByStatusAndCardIdOrderByCreatedAtDesc("OPEN", cardId);
    List<ListingResponse> listings = open.stream()
            .map(DtoMapper::toListingResponse)
            .toList();

    return ListListingsResponse.newBuilder().addAllListings(listings).build();
  }

  public ListListingsResponse listListingsByUser(long userId) {
    return ListListingsResponse.newBuilder()
            .addAllListings(listingRepository.findByUserIdOrderByCreatedAtDesc(userId).stream()
                    .map(DtoMapper::toListingResponse)
                    .toList())
            .build();
  }

  // UC14-returns empty if the listing does not exist
  // Throws IllegalStateException if it is already CLOSED
  @Transactional
  public Optional<ListingResponse> updateListing(long listingId, String cardId, int quantity) {
    Optional<TradeListingEntity> found = listingRepository.findById(listingId);
    if (found.isEmpty()) {
      return Optional.empty();
    }
    TradeListingEntity listing = found.get();
    if (!"OPEN".equals(listing.getStatus())) {
      throw new IllegalStateException("Only an open listing can be changed");
    }
    listing.setCardId(cardId);
    listing.setQuantity(quantity);
    // saveAndFlush: if the new card does not exist, it fails here (not later)
    return Optional.of(DtoMapper.toListingResponse(listingRepository.saveAndFlush(listing)));
  }

  // Returns empty if the listing does not exist
  @Transactional
  public Optional<ListingResponse> closeListing(long listingId) {
    Optional<TradeListingEntity> found = listingRepository.findById(listingId);
    if (found.isEmpty()) {
      return Optional.empty();
    }
    TradeListingEntity listing = found.get();
    listing.setStatus("CLOSED");
    return Optional.of(DtoMapper.toListingResponse(listingRepository.saveAndFlush(listing)));
  }

  // Saves the trade and both of its cards together. If one card or user does not exist,
  // the whole thing is rolled back, so we never end up with a trade that has only one card.
  @Transactional
  public TradeResponse createTrade(long offererId, long receiverId, List<TradeItemMessage> items) {
    TradeEntity trade = tradeRepository.saveAndFlush(new TradeEntity(offererId, receiverId));

    List<TradeItemEntity> itemEntities = items.stream()
            .map(item -> new TradeItemEntity(
                    trade.getId(),
                    item.getFromUserId(),
                    item.getCardId(),
                    item.hasListingId() ? item.getListingId() : null,
                    item.getQuantity()))
            .toList();

    List<TradeItemEntity> savedItems = tradeItemRepository.saveAllAndFlush(itemEntities);
    return DtoMapper.toTradeResponse(trade, savedItems);
  }

  // returns empty if the trade does not exist
  public Optional<TradeResponse> getTrade(long tradeId) {
    return tradeRepository.findById(tradeId).map(this::withItems);
  }

  // every trade the user is part of, newest first. Loads all the items in one query.
  public ListTradesResponse listTradesByUser(long userId) {
    List<TradeEntity> trades = tradeRepository.findByOffererIdOrReceiverIdOrderByCreatedAtDesc(userId, userId);
    List<Long> tradeIds = trades.stream().map(TradeEntity::getId).toList();

    Map<Long, List<TradeItemEntity>> itemsByTrade = tradeItemRepository.findByTradeIdIn(tradeIds).stream()
            .collect(Collectors.groupingBy(TradeItemEntity::getTradeId));

    return ListTradesResponse.newBuilder()
            .addAllTrades(trades.stream()
                    .map(t -> DtoMapper.toTradeResponse(t, itemsByTrade.getOrDefault(t.getId(), List.of())))
                    .toList())
            .build();
  }

  // ACCEPTED, DECLINED or CANCELLED, returns empty if the trade does not exist
  // throws IllegalStateException if the trade can't move to that status from where it is now
  @Transactional
  public Optional<TradeResponse> updateTradeStatus(long tradeId, String newStatus) {
    Optional<TradeEntity> found = tradeRepository.findById(tradeId);
    if (found.isEmpty()) {
      return Optional.empty();
    }
    TradeEntity trade = found.get();
    String current = trade.getStatus();

    // an offer can be accepted, declined or cancelled while it is still PROPOSED,
    // and an accepted trade can still be cancelled before both have confirmed
    boolean allowed = "PROPOSED".equals(current)
            || ("ACCEPTED".equals(current) && "CANCELLED".equals(newStatus));
    if (!allowed) {
      throw new IllegalStateException("A " + current + " trade can't be changed to " + newStatus);
    }

    trade.setStatus(newStatus);
    tradeRepository.saveAndFlush(trade);

    // when the owner accepts one offer, the other open offers on the same listing are declined
    if ("ACCEPTED".equals(newStatus)) {
      declineOtherOffers(trade);
    }
    return Optional.of(withItems(trade));
  }

  // One user says the cards were swapped. When both have, the trade is COMPLETED
  // and the listing is closed, all in the same transaction.
  // Returns empty if the trade does not exist.
  // Throws IllegalStateException if the trade is not ACCEPTED,
  // and IllegalArgumentException if the user is not part of the trade.
  @Transactional
  public Optional<TradeResponse> confirmTrade(long tradeId, long userId) {
    Optional<TradeEntity> found = tradeRepository.findById(tradeId);
    if (found.isEmpty()) {
      return Optional.empty();
    }
    TradeEntity trade = found.get();

    if (!"ACCEPTED".equals(trade.getStatus())) {
      throw new IllegalStateException("Only an accepted trade can be confirmed");
    }

    if (trade.getOffererId() == userId) {
      trade.setOffererConfirmed(true);
    } else if (trade.getReceiverId() == userId) {
      trade.setReceiverConfirmed(true);
    } else {
      throw new IllegalArgumentException("User " + userId + " is not part of this trade");
    }

    List<TradeItemEntity> items = tradeItemRepository.findByTradeId(trade.getId());

    if (trade.isOffererConfirmed() && trade.isReceiverConfirmed()) {
      trade.setStatus("COMPLETED");
      trade.setCompletedAt(Instant.now());
      closeListingsOf(items);
    }

    tradeRepository.saveAndFlush(trade);
    return Optional.of(DtoMapper.toTradeResponse(trade, items));
  }


  private TradeResponse withItems(TradeEntity trade) {
    return DtoMapper.toTradeResponse(trade, tradeItemRepository.findByTradeId(trade.getId()));
  }

  // finds the listing this trade is for, and declines every other PROPOSED offer on it
  private void declineOtherOffers(TradeEntity accepted) {
    for (TradeItemEntity item : tradeItemRepository.findByTradeId(accepted.getId())) {
      if (item.getListingId() == null) {
        continue;   // the offered card, not the listed one
      }
      List<Long> otherTradeIds = tradeItemRepository.findByListingId(item.getListingId()).stream()
              .map(TradeItemEntity::getTradeId)
              .filter(id -> !id.equals(accepted.getId()))
              .toList();

      for (TradeEntity other : tradeRepository.findAllById(otherTradeIds)) {
        if ("PROPOSED".equals(other.getStatus())) {
          other.setStatus("DECLINED");
        }
      }
    }
    tradeRepository.flush();
  }

  // the listed card has been swapped, so its listing is no longer open
  private void closeListingsOf(List<TradeItemEntity> items) {
    for (TradeItemEntity item : items) {
      if (item.getListingId() != null) {
        listingRepository.findById(item.getListingId())
                .ifPresent(listing -> listing.setStatus("CLOSED"));
      }
    }
  }
}