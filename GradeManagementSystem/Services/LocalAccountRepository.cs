using Microsoft.Maui.Storage;
using SQLite;

namespace GradeManagementSystem.Services;

public sealed class LocalAccountRepository : ILocalAccountRepository
{
    private readonly string _databasePath = Path.Combine(
        FileSystem.AppDataDirectory,
        "student-grade-management.db3");
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private SQLiteAsyncConnection? _database;

    public async Task<bool> HasAdministratorAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var database = await GetDatabaseAsync();
        return await database.Table<LocalAccount>().CountAsync() > 0;
    }

    public async Task<LocalAccount?> FindAdministratorByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalizedUsername = NormalizeUsername(username);
        var database = await GetDatabaseAsync();

        return await database.Table<LocalAccount>()
            .Where(account => account.NormalizedUsername == normalizedUsername)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> TryCreateInitialAdministratorAsync(
        LocalAccount account,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var database = await GetDatabaseAsync();
        var created = false;

        await database.RunInTransactionAsync(connection =>
        {
            if (connection.Table<LocalAccount>().Any())
            {
                return;
            }

            connection.Insert(account);
            created = true;
        });

        return created;
    }

    private async Task<SQLiteAsyncConnection> GetDatabaseAsync()
    {
        if (_database is not null)
        {
            return _database;
        }

        await _initializationLock.WaitAsync();
        try
        {
            if (_database is null)
            {
                var database = new SQLiteAsyncConnection(_databasePath);
                await database.CreateTableAsync<LocalAccount>();
                _database = database;
            }

            return _database;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    private static string NormalizeUsername(string username) => username.Trim().ToUpperInvariant();
}
