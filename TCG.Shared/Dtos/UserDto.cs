namespace TCG.Shared.Dtos;

// A user as T1 sees it. Never has the password hash: that stays between T2 and T3.
public class UserDto
{
    public long Id { get; set; }
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";      // USER | ADMIN
    public DateTimeOffset CreatedAt { get; set; }
}
