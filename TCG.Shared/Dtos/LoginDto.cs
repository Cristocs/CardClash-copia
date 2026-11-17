namespace TCG.Shared.Dtos;

// Body of POST /api/auth/login (UC2)
public class LoginDto
{
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
}
