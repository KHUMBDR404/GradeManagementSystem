using System.Security.Cryptography;
using Microsoft.Maui.Storage;
using SQLite;

namespace GradeManagementSystem.Services;

public sealed class AuthSession : IAuthSession
{
    private const string SessionUsernameKey = "grade-management-authenticated-username";
    private readonly ISecureStorage _secureStorage;
    private readonly IAuthService _authService;
    private bool _initialized;

    public AuthSession(ISecureStorage secureStorage, IAuthService authService)
    {
        _secureStorage = secureStorage;
        _authService = authService;
    }

    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(Username);

    public string? Username { get; private set; }

    public string? WarningMessage { get; private set; }

    public event Action? AuthenticationStateChanged;

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;

        try
        {
            var savedUsername = await _secureStorage.GetAsync(SessionUsernameKey);
            if (string.IsNullOrWhiteSpace(savedUsername))
            {
                return;
            }

            if (await _authService.AdministratorExistsAsync(savedUsername))
            {
                Username = savedUsername;
            }
            else
            {
                _secureStorage.Remove(SessionUsernameKey);
            }
        }
        catch (CryptographicException)
        {
            WarningMessage = "The saved sign-in session could not be restored. Please sign in again.";
        }
        catch (InvalidOperationException)
        {
            WarningMessage = "Secure session storage is unavailable. Please sign in again.";
        }
        catch (SQLiteException)
        {
            WarningMessage = "The local account database is unavailable, so the saved session could not be restored.";
        }
    }

    public async Task<bool> StartSessionAsync(string username)
    {
        try
        {
            await _secureStorage.SetAsync(SessionUsernameKey, username);
            Username = username;
            WarningMessage = null;
            AuthenticationStateChanged?.Invoke();
            return true;
        }
        catch (CryptographicException)
        {
            WarningMessage = "Secure session storage failed. You were not signed in.";
            return false;
        }
        catch (InvalidOperationException)
        {
            WarningMessage = "Secure session storage is unavailable. You were not signed in.";
            return false;
        }
    }

    public void ClearSession()
    {
        Username = null;
        WarningMessage = null;

        try
        {
            _secureStorage.Remove(SessionUsernameKey);
        }
        catch (CryptographicException)
        {
            WarningMessage = "You were signed out, but secure session data could not be removed.";
        }
        catch (InvalidOperationException)
        {
            WarningMessage = "You were signed out, but secure session storage is unavailable.";
        }
        finally
        {
            AuthenticationStateChanged?.Invoke();
        }
    }
}
