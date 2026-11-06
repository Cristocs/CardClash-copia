namespace TCG.Shared.Model;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "";

    // No password here: this class travels to every tier, including Blazor.
    // The password hash only lives in the data server (T3).
}