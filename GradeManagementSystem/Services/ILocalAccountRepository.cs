namespace GradeManagementSystem.Services;

public interface ILocalAccountRepository
{
    Task<bool> HasAdministratorAsync(CancellationToken cancellationToken = default);

    Task<LocalAccount?> FindAdministratorByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default);

    Task<bool> TryCreateInitialAdministratorAsync(
        LocalAccount account,
        CancellationToken cancellationToken = default);
}
