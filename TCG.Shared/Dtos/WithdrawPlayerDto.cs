namespace TCG.Shared.Dtos;

// Body of POST /api/tournaments/{id}/withdraw
// UserId = the player who leaves. After login (R-34) this comes from the logged-in user instead.
public class WithdrawPlayerDto
{
    public long UserId { get; set; }
}
