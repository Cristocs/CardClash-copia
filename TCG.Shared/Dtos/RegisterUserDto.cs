namespace TCG.Shared.Dtos;

// Body of POST /api/users (UC1). T2 hashes the password before it goes to T3.
public class RegisterUserDto
{
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}
