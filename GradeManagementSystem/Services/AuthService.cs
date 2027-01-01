using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace GradeManagementSystem.Services;

public sealed class AuthService : IAuthService
{
    private const string LoginEndpoint = "/api/auth/login";
    private readonly HttpClient _httpClient;
    private readonly string? _apiBaseUrl;

    public AuthService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _apiBaseUrl = configuration["Authentication:ApiBaseUrl"];
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password))
        {
            return AuthResult.Failure("Enter your username or email and password.");
        }

        if (string.IsNullOrWhiteSpace(_apiBaseUrl))
        {
            return AuthResult.Failure("The login service is not configured yet. Set Authentication:ApiBaseUrl in Resources/Raw/appsettings.json.");
        }

        if (!Uri.TryCreate(_apiBaseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(baseUri.UserInfo))
        {
            return AuthResult.Failure("The login service must use a valid HTTPS base URL.");
        }

        var endpoint = new Uri(baseUri, LoginEndpoint);

        try
        {
            using var response = await _httpClient.PostAsJsonAsync(endpoint, request, cancellationToken);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                return AuthResult.Failure("The username or password is incorrect.");
            }

            if (!response.IsSuccessStatusCode)
            {
                return AuthResult.Failure("The login service returned an error. Please try again later.");
            }

            var loginResponse = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: cancellationToken);

            if (string.IsNullOrWhiteSpace(loginResponse?.AccessToken))
            {
                return AuthResult.Failure("The login service returned an invalid response.");
            }

            return AuthResult.Success(loginResponse);
        }
        catch (HttpRequestException)
        {
            return AuthResult.Failure("Unable to reach the login service. Check your connection and try again.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return AuthResult.Failure("The login request timed out. Please try again.");
        }
        catch (JsonException)
        {
            return AuthResult.Failure("The login service returned an invalid response.");
        }
    }
}
