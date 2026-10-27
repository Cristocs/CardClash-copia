package dk.via.pro3.tcglogicserverjava.services;

import dk.via.pro3.tcglogicserverjava.mappers.DtoMapper;
import dk.via.pro3.tcglogicserverjava.repository.CardRepository;
import dk.via.pro3.tcglogicserverjava.repository.FormatRepository;
import dk.via.tcg.grpc.CardResponse;
import dk.via.tcg.grpc.FormatResponse;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;
import java.util.Locale;
import java.util.Optional;

// Data Service layer: asks the repositories, maps entities -> gRPC DTOs. No rule logic (that's T2).
@Service
@Transactional(readOnly = true)
public class CardDataService {

  private final CardRepository cardRepository;
  private final FormatRepository formatRepository;

  public CardDataService(CardRepository cardRepository, FormatRepository formatRepository) {
    this.cardRepository = cardRepository;
    this.formatRepository = formatRepository;
  }

  public List<CardResponse> getCardsByIds(List<String> ids) {
    if (ids.isEmpty()) {
      return List.of();
    }
    // one query for all ids; ids that don't exist are simply not returned -> T2 reports UNKNOWN_CARD
    return cardRepository.findAllById(ids.stream().distinct().toList())
        .stream()
        .map(DtoMapper::toCardResponse)
        .toList();
  }

  public Optional<FormatResponse> getFormat(String name) {
    // T2 may send "Standard", the DB id is "standard"
    return formatRepository.findById(name.toLowerCase(Locale.ROOT))
        .map(DtoMapper::toFormatResponse);
  }
}
