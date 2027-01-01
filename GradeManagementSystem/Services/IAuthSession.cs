namespace GradeManagementSystem.Services;

public interface IAuthSession
{
    bool IsAuthenticated { get; }

    string? Username { get; }

    string? WarningMessage { get; }

    event Action? AuthenticationStateChanged;

    Task InitializeAsync();

    Task<bool> StartSessionAsync(string username);

    void ClearSession();
}
