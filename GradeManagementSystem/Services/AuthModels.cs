using System.Text.Json.Serialization;

namespace GradeManagementSystem.Services;

public sealed class LoginRequest
{
    [JsonPropertyName("username")]
    public string Username { get; init; } = string.Empty;

    [JsonPropertyName("password")]
    public string Password { get; init; } = string.Empty;
}

public sealed class LoginResponse
{
    [JsonPropertyName("accessToken")]
    public string? AccessToken { get; init; }

    [JsonPropertyName("tokenType")]
    public string? TokenType { get; init; }

    [JsonPropertyName("expiresAtUtc")]
    public DateTimeOffset? ExpiresAtUtc { get; init; }
}

public sealed record AuthResult(bool IsAuthenticated, string? ErrorMessage, LoginResponse? Response)
{
    public static AuthResult Success(LoginResponse response) => new(true, null, response);

    public static AuthResult Failure(string errorMessage) => new(false, errorMessage, null);
}
