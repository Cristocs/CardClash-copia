using Microsoft.AspNetCore.Mvc;
using TCG.Shared.Dtos;
using TCGLogicServer.Services;
using TCGLogicServer.Validation;

namespace TCGLogicServer.Controllers;

// ── R-34 Register (UC1), log in (UC2) and roles ──
// The password is hashed here with BCrypt; T3 only ever sees the hash.
[ApiController]
[Route("api")]
public class UsersController : ControllerBase
{
    private readonly UserGrpcClient _userClient;

    public UsersController(UserGrpcClient userClient)
    {
        _userClient = userClient;
    }

    // POST /api/users   body: { "username": "ania", "email": "ania@test.dk", "password": "..." }
    // A taken username or email gives 409 with the reason (UC1 3a)
    [HttpPost("users")]
    public async Task<ActionResult<UserDto>> Register(RegisterUserDto request)
    {
        var error = UserRules.CheckRegister(request);
        if (error is not null)
            return BadRequest(error);

        var hash = BCrypt.Net.BCrypt.HashPassword(request.Password);
        var created = await _userClient.CreateUserAsync(request, hash);
        return CreatedAtAction(nameof(GetUser), new { id = created.Id }, created);
    }

    // GET /api/users/2
    [HttpGet("users/{id:long}")]
    public async Task<ActionResult<UserDto>> GetUser(long id)
    {
        if (id <= 0)
            return BadRequest("Invalid user id");

        return Ok(await _userClient.GetUserAsync(id));
    }

    // POST /api/auth/login   body: { "username": "ash", "password": "password123" }
    // Wrong username and wrong password give the same answer (UC2 3a)
    [HttpPost("auth/login")]
    public async Task<ActionResult<UserDto>> Login(LoginDto request)
    {
        var error = UserRules.CheckLogin(request);
        if (error is not null)
            return BadRequest(error);

        var found = await _userClient.FindForLoginAsync(request.Username);
        if (found is null || !BCrypt.Net.BCrypt.Verify(request.Password, found.Value.PasswordHash))
            return Unauthorized("The username or password is incorrect");

        return Ok(found.Value.User);
    }
}
