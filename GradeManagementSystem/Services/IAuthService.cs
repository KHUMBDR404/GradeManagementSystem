namespace GradeManagementSystem.Services;

public interface IAuthService
{
    Task<AuthServiceStatus> GetStatusAsync(CancellationToken cancellationToken = default);

    Task<bool> AdministratorExistsAsync(
        string username,
        CancellationToken cancellationToken = default);

    Task<AuthResult> CreateInitialAdministratorAsync(
        AdministratorSetupRequest request,
        CancellationToken cancellationToken = default);

    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}
