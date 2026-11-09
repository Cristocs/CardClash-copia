using Microsoft.AspNetCore.Mvc;
using TCG.Shared.Dtos;
using TCGLogicServer.Services;

namespace TCGLogicServer.Controllers;

[ApiController]
[Route("api/users/{userId:long}/collection")]
public class CollectionController : ControllerBase
{
    private readonly CollectionGrpcClient _collectionClient;

    public CollectionController(CollectionGrpcClient collectionClient)
    {
        _collectionClient = collectionClient;
    }

    // GET /api/users/5/collection
    [HttpGet]
    public async Task<ActionResult<CollectionDto>> GetCollection(long userId)
    {
        if (userId <= 0)
            return BadRequest("Invalid user id");

        // gRPC errors from T3 are turned into HTTP errors by GrpcExceptionFilter
        return Ok(await _collectionClient.GetCollectionAsync(userId));
    }

    // PUT /api/users/5/collection/sv1-25   body: { "quantity": 3 }
    [HttpPut("{cardId}")]
    public async Task<ActionResult<CollectionEntryDto>> SetEntry(
        long userId, string cardId, SetQuantityDto request)
    {
        if (userId <= 0)
            return BadRequest("Invalid user id");

        if (string.IsNullOrWhiteSpace(cardId))
            return BadRequest("Card id is required");

        if (request.Quantity < 0)
            return BadRequest("Quantity cannot be negative");

        return Ok(await _collectionClient.SetCollectionEntryAsync(userId, cardId, request.Quantity));
    }
}