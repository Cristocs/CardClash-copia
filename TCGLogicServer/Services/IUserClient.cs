using TCG.Shared.Dtos;

namespace TCGLogicServer.Services;

// What T2 can ask about users. Implemented by UserGrpcClient.
public interface IUserClient
{
    Task<UserDto> CreateUserAsync(RegisterUserDto request, string passwordHash);
    Task<UserDto> GetUserAsync(long id);
    Task<(UserDto User, string PasswordHash)?> FindForLoginAsync(string username);
}
