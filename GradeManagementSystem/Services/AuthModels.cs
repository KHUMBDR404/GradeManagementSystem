namespace GradeManagementSystem.Services;

public sealed class LoginRequest
{
    public string Username { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;
}

public sealed class AdministratorSetupRequest
{
    public string Username { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;
}

public sealed record AuthResult(
    bool Succeeded,
    bool IsAuthenticated,
    string? ErrorMessage,
    string? Username)
{
    public static AuthResult Authenticated(string username) => new(true, true, null, username);

    public static AuthResult AccountCreated(string username) => new(true, false, null, username);

    public static AuthResult Failure(string errorMessage) => new(false, false, errorMessage, null);
}

public sealed record AuthServiceStatus(bool IsSetupRequired, string? ErrorMessage);
