using System.Security.Cryptography;
using System.Text.RegularExpressions;
using SQLite;

namespace GradeManagementSystem.Services;

public sealed class AuthService : IAuthService
{
    private const int PasswordHashIterations = 600_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int MinimumSupportedIterations = 100_000;
    private const int MaximumSupportedIterations = 1_000_000;
    private static readonly Regex UsernamePattern = new(
        "^[A-Za-z0-9._-]{3,50}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly ILocalAccountRepository _accounts;

    public AuthService(ILocalAccountRepository accounts)
    {
        _accounts = accounts;
    }

    public async Task<AuthServiceStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var hasAdministrator = await _accounts.HasAdministratorAsync(cancellationToken);
            return new AuthServiceStatus(!hasAdministrator, null);
        }
        catch (SQLiteException)
        {
            return new AuthServiceStatus(false, "The local authentication database is unavailable. Please restart the app and try again.");
        }
    }

    public async Task<AuthResult> CreateInitialAdministratorAsync(
        AdministratorSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var username = request.Username.Trim();
        if (!UsernamePattern.IsMatch(username))
        {
            return AuthResult.Failure("Use 3–50 characters: letters, numbers, periods, underscores, or hyphens.");
        }

        if (request.Password.Length < 12)
        {
            return AuthResult.Failure("Choose a password with at least 12 characters.");
        }

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = await Task.Run(
            () => Rfc2898DeriveBytes.Pbkdf2(
                request.Password,
                salt,
                PasswordHashIterations,
                HashAlgorithmName.SHA256,
                HashSize),
            cancellationToken);

        try
        {
            var created = await _accounts.TryCreateInitialAdministratorAsync(
                new LocalAccount
                {
                    Username = username,
                    NormalizedUsername = NormalizeUsername(username),
                    PasswordSalt = salt,
                    PasswordHash = hash,
                    PasswordHashIterations = PasswordHashIterations
                },
                cancellationToken);

            return created
                ? AuthResult.AccountCreated(username)
                : AuthResult.Failure("An administrator account has already been set up.");
        }
        catch (SQLiteException)
        {
            return AuthResult.Failure("The administrator account could not be saved to the local database.");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(salt);
            CryptographicOperations.ZeroMemory(hash);
        }
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password))
        {
            return AuthResult.Failure("Enter your username and password.");
        }

        try
        {
            var account = await _accounts.FindAdministratorByUsernameAsync(
                request.Username,
                cancellationToken);

            if (account is null)
            {
                return AuthResult.Failure("The username or password is incorrect.");
            }

            bool isPasswordValid;
            try
            {
                isPasswordValid = await Task.Run(
                    () => IsPasswordValid(request.Password, account),
                    cancellationToken);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(account.PasswordSalt);
                CryptographicOperations.ZeroMemory(account.PasswordHash);
            }

            if (!isPasswordValid)
            {
                return AuthResult.Failure("The username or password is incorrect.");
            }

            return AuthResult.Authenticated(account.Username);
        }
        catch (SQLiteException)
        {
            return AuthResult.Failure("The local authentication database is unavailable. Please try again.");
        }
    }

    public async Task<bool> AdministratorExistsAsync(
        string username,
        CancellationToken cancellationToken = default)
    {
        var account = await _accounts.FindAdministratorByUsernameAsync(username, cancellationToken);
        return account is not null;
    }

    private static bool IsPasswordValid(string password, LocalAccount account)
    {
        if (account.PasswordSalt.Length != SaltSize ||
            account.PasswordHash.Length != HashSize ||
            account.PasswordHashIterations is < MinimumSupportedIterations or > MaximumSupportedIterations)
        {
            return false;
        }

        var candidateHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            account.PasswordSalt,
            account.PasswordHashIterations,
            HashAlgorithmName.SHA256,
            HashSize);

        try
        {
            return CryptographicOperations.FixedTimeEquals(candidateHash, account.PasswordHash);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(candidateHash);
        }
    }

    private static string NormalizeUsername(string username) => username.Trim().ToUpperInvariant();
}
