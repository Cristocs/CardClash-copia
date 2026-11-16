package dk.via.pro3.tcglogicserverjava.services;

import dk.via.pro3.tcglogicserverjava.entities.FormatEntity;
import dk.via.pro3.tcglogicserverjava.mappers.DtoMapper;
import dk.via.pro3.tcglogicserverjava.repository.CardRepository;
import dk.via.pro3.tcglogicserverjava.repository.FormatRepository;
import dk.via.tcg.grpc.CardResponse;
import dk.via.tcg.grpc.FormatRequest;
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

  // ── R-21 Formats (UC3). The rules (sizes > 0, no edits while a tournament runs) live in T2. ──

  public List<FormatResponse> listFormats() {
    return formatRepository.findAll().stream()
        .map(DtoMapper::toFormatResponse)
        .toList();
  }

  // throws IllegalStateException if a format with that id already exists (UC3 4a)
  @Transactional
  public FormatResponse createFormat(FormatRequest request) {
    String id = normalizeId(request.getId());
    // save() on an existing id would overwrite it, so check first
    if (formatRepository.existsById(id)) {
      throw new IllegalStateException("A format called '" + id + "' already exists");
    }
    FormatEntity format = new FormatEntity(id, request.getDeckSize(), request.getMaxCopies(),
        request.getMaxAceSpec(), normalizeMarks(request.getLegalMarksList()));
    return DtoMapper.toFormatResponse(formatRepository.saveAndFlush(format));
  }

  // returns empty if there is no format with that id
  @Transactional
  public Optional<FormatResponse> updateFormat(FormatRequest request) {
    Optional<FormatEntity> found = formatRepository.findById(normalizeId(request.getId()));
    if (found.isEmpty()) {
      return Optional.empty();
    }
    FormatEntity format = found.get();
    format.setDeckSize(request.getDeckSize());
    format.setMaxCopies(request.getMaxCopies());
    format.setMaxAceSpec(request.getMaxAceSpec());
    format.setLegalMarks(normalizeMarks(request.getLegalMarksList()));
    return Optional.of(DtoMapper.toFormatResponse(formatRepository.saveAndFlush(format)));
  }

  // "Standard " -> "standard", like getFormat
  private static String normalizeId(String id) {
    return id.trim().toLowerCase(Locale.ROOT);
  }

  // [" h", "I", "i"] -> ["H", "I"]
  private static List<String> normalizeMarks(List<String> marks) {
    return marks.stream()
        .map(m -> m.trim().toUpperCase(Locale.ROOT))
        .filter(m -> !m.isEmpty())
        .distinct()
        .toList();
  }
}
