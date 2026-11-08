using Grpc.Core;
using Microsoft.AspNetCore.Mvc;
using TCG.Shared.Dtos;
using TCGLogicServer.Services;
using GrpcStatus = Grpc.Core.StatusCode;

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

        try
        {
            return Ok(await _collectionClient.GetCollectionAsync(userId));
        }
        catch (RpcException e)
        {
            return FromGrpcError(e);
        }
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

        try
        {
            return Ok(await _collectionClient.SetCollectionEntryAsync(userId, cardId, request.Quantity));
        }
        catch (RpcException e)
        {
            return FromGrpcError(e);
        }
    }

    // gRPC error from T3 -> HTTP error for Blazor
    private ObjectResult FromGrpcError(RpcException e) => e.StatusCode switch
    {
        GrpcStatus.NotFound => NotFound(e.Status.Detail),
        GrpcStatus.InvalidArgument => BadRequest(e.Status.Detail),
        GrpcStatus.Unavailable => StatusCode(503, "Data server is not reachable"),
        _ => StatusCode(500, "Something went wrong in the data server")
    };
}