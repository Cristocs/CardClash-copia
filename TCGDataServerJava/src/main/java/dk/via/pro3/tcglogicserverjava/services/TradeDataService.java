package dk.via.pro3.tcglogicserverjava.services;

import dk.via.pro3.tcglogicserverjava.entities.TradeListingEntity;
import dk.via.pro3.tcglogicserverjava.mappers.DtoMapper;
import dk.via.pro3.tcglogicserverjava.repository.TradeListingRepository;
import dk.via.tcg.grpc.ListListingsResponse;
import dk.via.tcg.grpc.ListingResponse;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.math.BigDecimal;
import java.util.List;
import java.util.Optional;

// Reads/writes the trading tables and maps rows to gRPC messages. Rules live in T2.
// S1-13 (Cristobal): listings. S1-14 (trades) and S1-15 (ratings) add their methods here.
@Service
@Transactional(readOnly = true)
public class TradeDataService {

  private final TradeListingRepository listingRepository;

  public TradeDataService(TradeListingRepository listingRepository) {
    this.listingRepository = listingRepository;
  }

  // ── Listings (S1-13) ──

  @Transactional
  public ListingResponse createListing(long userId, String cardId, int quantity,
      BigDecimal value, String type) {
    TradeListingEntity listing = new TradeListingEntity(userId, cardId, quantity, value, type);
    // saveAndFlush: if the user or card does not exist, it fails here (not later)
    return DtoMapper.toListingResponse(listingRepository.saveAndFlush(listing));
  }

  // cardId / type == null means "no filter"
  public ListListingsResponse listOpenListings(String cardId, String type) {
    List<ListingResponse> listings = listingRepository.findByStatusOrderByCreatedAtDesc("OPEN")
        .stream()
        .filter(l -> cardId == null || l.getCardId().equals(cardId))
        .filter(l -> type == null || l.getType().equals(type))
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