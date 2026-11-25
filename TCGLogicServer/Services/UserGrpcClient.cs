using System.Globalization;
using Grpc.Core;
using TCG.Grpc;
using TCG.Shared.Dtos;

namespace TCGLogicServer.Services;

// Talks to the Java data server (T3) for users (R-16 / R-34).
// The password hash comes back from T3 only for the login check and is never put in a UserDto.
public class UserGrpcClient : IUserClient
{
    private readonly UserService.UserServiceClient _client;

    public UserGrpcClient(UserService.UserServiceClient client)
    {
        _client = client;
    }

    public async Task<UserDto> CreateUserAsync(RegisterUserDto request, string passwordHash)
    {
        var response = await _client.CreateUserAsync(new CreateUserRequest
        {
            Username = request.Username.Trim(),
            Email = request.Email.Trim(),
            PasswordHash = passwordHash
        });
        return ToDto(response);
    }

    public async Task<UserDto> GetUserAsync(long id)
    {
        var response = await _client.GetUserByIdAsync(new IdRequest { Id = id });
        return ToDto(response);
    }

    // null if there is no such user, so a missing user and a wrong password look the same at login
    public async Task<(UserDto User, string PasswordHash)?> FindForLoginAsync(string username)
    {
        try
        {
            var response = await _client.GetUserByUsernameAsync(new GetUserByUsernameRequest { Username = username.Trim() });
            return (ToDto(response), response.PasswordHash);
        }
        catch (RpcException e) when (e.StatusCode == StatusCode.NotFound)
        {
            return null;
        }
    }

    // turns a user from T3 into a DTO for Blazor, without the password hash
    private static UserDto ToDto(UserResponse u) => new()
    {
        Id = u.Id,
        Username = u.Username,
        Email = u.Email,
        Role = u.Role,
        CreatedAt = DateTimeOffset.Parse(u.CreatedAt, CultureInfo.InvariantCulture)
    };
}
