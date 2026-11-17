package dk.via.pro3.tcglogicserverjava.services;

import dk.via.pro3.tcglogicserverjava.entities.AppUserEntity;
import dk.via.pro3.tcglogicserverjava.entities.AvailabilityEntity;
import dk.via.pro3.tcglogicserverjava.entities.MatchRequestEntity;
import dk.via.pro3.tcglogicserverjava.mappers.DtoMapper;
import dk.via.pro3.tcglogicserverjava.repository.AvailabilityRepository;
import dk.via.pro3.tcglogicserverjava.repository.MatchRequestRepository;
import dk.via.pro3.tcglogicserverjava.repository.UserRepository;
import dk.via.tcg.grpc.FindOpponentsResponse;
import dk.via.tcg.grpc.ListAvailabilityResponse;
import dk.via.tcg.grpc.ListMatchRequestsResponse;
import dk.via.tcg.grpc.MatchRequestResponse;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Instant;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;

// Reads/writes availability and match_request. Rules (overlaps, who may answer...) live in T2.
// Availability: R-18 (Cristobal). Find opponents: R-20 (Angel). Match requests: R-19 (Ania).
@Service
@Transactional(readOnly = true)
public class MatchmakingDataService {

  private final AvailabilityRepository availabilityRepository;
  private final MatchRequestRepository matchRequestRepository;
  private final UserRepository userRepository;

  public MatchmakingDataService(AvailabilityRepository availabilityRepository,
      MatchRequestRepository matchRequestRepository,
      UserRepository userRepository) {
    this.availabilityRepository = availabilityRepository;
    this.matchRequestRepository = matchRequestRepository;
    this.userRepository = userRepository;
  }

  // One time slot as it comes from the controller, already parsed
  public record Slot(String formatId, Instant startTime, Instant endTime) {}

  // ── Availability ──

  // UC11: the new list replaces the old one in one transaction. An empty list removes all slots (3c).
  @Transactional
  public ListAvailabilityResponse setAvailability(long userId, List<Slot> slots) {
    availabilityRepository.deleteByUserId(userId);
    availabilityRepository.flush();
    for (Slot slot : slots) {
      availabilityRepository.save(new AvailabilityEntity(userId, slot.formatId(), slot.startTime(), slot.endTime()));
    }
    // flush: fails here if the user or a format does not exist, and nothing is saved
    availabilityRepository.flush();
    return listAvailability(userId);
  }

  public ListAvailabilityResponse listAvailability(long userId) {
    return ListAvailabilityResponse.newBuilder()
        .addAllSlots(availabilityRepository.findByUserIdOrderByStartTimeAsc(userId)
            .stream()
            .map(DtoMapper::toAvailabilityResponse)
            .toList())
        .build();
  }

  // ── Find opponents (R-20) ──

  // other users who are free in the same format at some point between start and end
  public FindOpponentsResponse findOpponents(long userId, String formatId, Instant start, Instant end) {
    List<AvailabilityEntity> slots = availabilityRepository
        .findByFormatIdAndUserIdNotAndStartTimeLessThanAndEndTimeGreaterThanOrderByStartTimeAsc(
            formatId, userId, end, start);

    // one query for all the usernames instead of one per slot
    List<Long> userIds = slots.stream().map(AvailabilityEntity::getUserId).distinct().toList();
    Map<Long, String> usernames = userRepository.findAllById(userIds).stream()
        .collect(Collectors.toMap(AppUserEntity::getId, AppUserEntity::getUsername));

    return FindOpponentsResponse.newBuilder()
        .addAllOpponents(slots.stream()
            .map(slot -> DtoMapper.toOpponentMessage(slot, usernames.getOrDefault(slot.getUserId(), "")))
            .toList())
        .build();
  }

  // ── Match requests (R-19) ──

  @Transactional
  public MatchRequestResponse sendMatchRequest(long requesterId, long opponentId, String formatId, Instant proposedTime) {
    MatchRequestEntity request = new MatchRequestEntity(requesterId, opponentId, formatId, proposedTime);
    // saveAndFlush: if a user or the format does not exist, it fails here (not later)
    return DtoMapper.toMatchRequestResponse(matchRequestRepository.saveAndFlush(request));
  }

  public Optional<MatchRequestResponse> getMatchRequest(long id) {
    return matchRequestRepository.findById(id).map(DtoMapper::toMatchRequestResponse);
  }

  public ListMatchRequestsResponse listMatchRequests(long userId) {
    return ListMatchRequestsResponse.newBuilder()
        .addAllRequests(matchRequestRepository.findByRequesterIdOrOpponentIdOrderByCreatedAtDesc(userId, userId)
            .stream()
            .map(DtoMapper::toMatchRequestResponse)
            .toList())
        .build();
  }

  // returns empty if the request does not exist
  // throws IllegalStateException if it was already answered, so an answer is never changed
  @Transactional
  public Optional<MatchRequestResponse> answerMatchRequest(long id, String status) {
    Optional<MatchRequestEntity> found = matchRequestRepository.findById(id);
    if (found.isEmpty()) {
      return Optional.empty();
    }
    MatchRequestEntity request = found.get();
    if (!request.getStatus().equals("PENDING")) {
      throw new IllegalStateException("This request is already " + request.getStatus());
    }
    request.setStatus(status);
    return Optional.of(DtoMapper.toMatchRequestResponse(matchRequestRepository.saveAndFlush(request)));
  }
}
