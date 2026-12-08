using LocationHeatMapApp.Models;
using SQLite;

namespace LocationHeatMapApp.Services;

/// <summary>
/// Encapsulates SQLite operations so UI code does not contain SQL details.
/// </summary>
public sealed class LocationDatabase
{
    private readonly SQLiteAsyncConnection _database;
    private bool _initialized;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);

    public LocationDatabase()
    {
        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "location-history.db3");
        _database = new SQLiteAsyncConnection(databasePath);
    }

    private async Task InitializeAsync()
    {
        if (_initialized)
            return;

        await _initializationLock.WaitAsync();
        try
        {
            if (_initialized)
                return;

            await _database.CreateTableAsync<LocationRecord>();
            _initialized = true;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    public async Task<int> SaveAsync(LocationRecord record)
    {
        await InitializeAsync();
        return await _database.InsertAsync(record);
    }

    public async Task<List<LocationRecord>> GetAllAsync()
    {
        await InitializeAsync();
        return await _database.Table<LocationRecord>()
            .OrderBy(record => record.RecordedAtUtc)
            .ToListAsync();
    }

    public async Task<int> GetCountAsync()
    {
        await InitializeAsync();
        return await _database.Table<LocationRecord>().CountAsync();
    }

    public async Task<int> ClearAsync()
    {
        await InitializeAsync();
        return await _database.DeleteAllAsync<LocationRecord>();
    }
}
