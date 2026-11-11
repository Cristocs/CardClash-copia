package dk.via.pro3.tcglogicserverjava.services;

import dk.via.pro3.tcglogicserverjava.entities.TradeListingEntity;
import dk.via.pro3.tcglogicserverjava.mappers.DtoMapper;
import dk.via.pro3.tcglogicserverjava.repository.TradeListingRepository;
import dk.via.tcg.grpc.ListListingsResponse;
import dk.via.tcg.grpc.ListingResponse;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;
import java.util.Optional;

// Reads/writes the trading tables and maps rows to gRPC messages. Rules live in T2.
// Listings: S1-13 (Cristobal). Trades (#48, Claudiu) add their methods here.
@Service
@Transactional(readOnly = true)
public class TradeDataService {

  private final TradeListingRepository listingRepository;

  public TradeDataService(TradeListingRepository listingRepository) {
    this.listingRepository = listingRepository;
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
    List<ListingResponse> listings = listingRepository.findByStatusOrderByCreatedAtDesc("OPEN")
        .stream()
        .filter(l -> cardId == null || l.getCardId().equals(cardId))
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

  // UC14. Returns empty if the listing does not exist.
  // Throws IllegalStateException if it is already CLOSED.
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
}