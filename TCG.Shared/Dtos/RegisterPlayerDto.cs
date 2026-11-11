namespace TCG.Shared.Dtos;


// this is the body of POST /api/tournaments/{id}/registrations
public class RegisterPlayerDto
{
    public long UserId { get; set; }
    public long DeckId { get; set; }
}