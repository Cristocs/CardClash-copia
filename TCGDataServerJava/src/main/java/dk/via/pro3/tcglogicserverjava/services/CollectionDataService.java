package dk.via.pro3.tcglogicserverjava.services;

import dk.via.pro3.tcglogicserverjava.entities.CollectionEntryEntity;
import dk.via.pro3.tcglogicserverjava.entities.CollectionEntryId;
import dk.via.pro3.tcglogicserverjava.mappers.DtoMapper;
import dk.via.pro3.tcglogicserverjava.repository.CollectionEntryRepository;
import dk.via.tcg.grpc.CollectionEntryMessage;
import dk.via.tcg.grpc.CollectionResponse;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

// Reads/writes collection_entry and maps rows to gRPC messages. Rules live in T2.
@Service
@Transactional(readOnly = true)
public class CollectionDataService {

  private final CollectionEntryRepository collectionRepository;

  public CollectionDataService(CollectionEntryRepository collectionRepository) {
    this.collectionRepository = collectionRepository;
  }

  public CollectionResponse getCollection(long userId) {
    return CollectionResponse.newBuilder()
        .setUserId(userId)
        .addAllEntries(collectionRepository.findByUserId(userId).stream()
            .map(DtoMapper::toCollectionEntryMessage)
            .toList())
        .build();
  }

  // This one writes, so it is not read-only
  @Transactional
  public CollectionEntryMessage setEntry(long userId, String cardId, int quantity) {
    CollectionEntryId id = new CollectionEntryId(userId, cardId);

    // The DB does not allow quantity 0, so 0 means "remove the row"
    if (quantity == 0) {
      collectionRepository.deleteById(id);
      return CollectionEntryMessage.newBuilder()
          .setUserId(userId)
          .setCardId(cardId)
          .setQuantity(0)
          .build();
    }

    // Update the row if it exists, otherwise create it
    CollectionEntryEntity entry = collectionRepository.findById(id)
        .orElseGet(() -> new CollectionEntryEntity(userId, cardId, quantity));
    entry.setQuantity(quantity);

    // saveAndFlush: if the user or card does not exist, it fails here (not later)
    return DtoMapper.toCollectionEntryMessage(collectionRepository.saveAndFlush(entry));
  }
}
