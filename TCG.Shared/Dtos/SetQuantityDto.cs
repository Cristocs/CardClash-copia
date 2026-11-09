namespace TCG.Shared.Dtos;

// Body of PUT /api/users/{userId}/collection/{cardId}
// Quantity 0 removes the card from the collection
public class SetQuantityDto
{
    public int Quantity { get; set; }
}