using System.Security.Cryptography;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using TCG.Shared.Dtos;

namespace BlazorApp1.Services;

// R-56: who is logged in on this browser tab.
// Kept in session storage (encrypted by ASP.NET), so it survives a page reload but not closing the tab.
// Session storage needs JavaScript, so pages call LoadAsync from OnAfterRenderAsync, never while prerendering.
public class AuthState
{
    private const string StorageKey = "user";
    private readonly ProtectedSessionStorage _storage;

    public AuthState(ProtectedSessionStorage storage)
    {
        _storage = storage;
    }

    public UserDto? User { get; private set; }
    public bool IsLoggedIn => User is not null;
    public bool IsAdmin => User?.Role == "ADMIN";

    // pages and the login box listen to this to redraw after a log in or log out
    public event Action? Changed;

    public async Task LoadAsync()
    {
        if (User is not null)
            return;

        try
        {
            var stored = await _storage.GetAsync<UserDto>(StorageKey);
            User = stored.Success ? stored.Value : null;
        }
        catch (CryptographicException)
        {
            // stored by an older run of the app with other keys: treat it as logged out
            User = null;
        }
        Changed?.Invoke();
    }

    public async Task LogInAsync(UserDto user)
    {
        User = user;
        await _storage.SetAsync(StorageKey, user);
        Changed?.Invoke();
    }

    public async Task LogOutAsync()
    {
        User = null;
        await _storage.DeleteAsync(StorageKey);
        Changed?.Invoke();
    }
}
