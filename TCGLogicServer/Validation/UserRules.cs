using TCG.Shared.Dtos;

namespace TCGLogicServer.Validation;

// Rules for accounts and roles (UC1, UC2). T3 only stores the users.
public static class UserRules
{
    public const string User = "USER";
    public const string Admin = "ADMIN";

    public const int MinUsernameLength = 3;     // same limits as the check in schema.sql
    public const int MaxUsernameLength = 30;
    public const int MinPasswordLength = 8;

    // UC1 2a: returns an error message, or null if the new account is fine
    public static string? CheckRegister(RegisterUserDto request)
    {
        var username = request.Username.Trim();
        if (username.Length < MinUsernameLength || username.Length > MaxUsernameLength)
            return $"The username must be {MinUsernameLength} to {MaxUsernameLength} characters";

        if (username.Contains(' '))
            return "The username can't contain spaces";

        var email = request.Email.Trim();
        if (email.Length < 3 || !email.Contains('@') || email.StartsWith('@') || email.EndsWith('@'))
            return "Enter a valid email";

        if (request.Password.Length < MinPasswordLength)
            return $"The password must be at least {MinPasswordLength} characters";

        return null;
    }

    public static string? CheckLogin(LoginDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password))
            return "Enter your username and password";

        return null;
    }

    // only admins organize tournaments, run rounds and manage formats
    public static string? CheckIsAdmin(UserDto user)
    {
        if (user.Role != Admin)
            return "Only an admin can do this";

        return null;
    }
}
