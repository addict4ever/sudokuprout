using SQLite;
using SudokuPouet.Core.Models;
using SudokuPouet.Core.Modes;

namespace SudokuPouet.Services;

/// <summary>
/// Base SQLite unique et asynchrone (l'ancienne version utilisait 2 bases synchrones sur le thread UI).
/// Initialisation paresseuse et protégée, migration automatique des anciennes statistiques.
/// </summary>
public sealed class AppDatabase
{
    private const string LegacyMigratedKey = "LegacyStatsMigrated";
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    public static string DatabasePath => Path.Combine(FileSystem.AppDataDirectory, "sudokupouet.db3");

    public async Task<SQLiteAsyncConnection> GetAsync()
    {
        if (_connection != null) return _connection;

        await _initLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_connection != null) return _connection;

            var connection = new SQLiteAsyncConnection(DatabasePath,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);
            await connection.CreateTableAsync<SavedGameEntity>().ConfigureAwait(false);
            await connection.CreateTableAsync<GameRecordEntity>().ConfigureAwait(false);
            await connection.CreateTableAsync<AchievementEntity>().ConfigureAwait(false);
            _connection = connection;

            await MigrateLegacyStatsAsync(connection).ConfigureAwait(false);
            return connection;
        }
        finally
        {
            _initLock.Release();
        }
    }

    private static async Task MigrateLegacyStatsAsync(SQLiteAsyncConnection target)
    {
        if (Preferences.Default.Get(LegacyMigratedKey, false)) return;

        var legacyPath = Path.Combine(FileSystem.AppDataDirectory, "sudoku_stats.db");
        try
        {
            if (File.Exists(legacyPath))
            {
                var legacy = new SQLiteAsyncConnection(legacyPath);
                try
                {
                    var rows = await legacy.QueryAsync<LegacyStatItem>("SELECT * FROM StatItem").ConfigureAwait(false);
                    var records = rows.Select(r => new GameRecordEntity
                    {
                        ModeId = GameModeCatalog.Find(r.Mode).Id.ToString(),
                        Difficulty = DifficultyExtensions.Parse(r.Difficulty).ToString(),
                        BoardSize = 9,
                        Status = "Won",
                        Won = true,
                        TimeSeconds = r.TimeInSeconds,
                        Errors = r.Errors,
                        Score = r.FinalScore,
                        Stars = Math.Clamp((r.Stars ?? "").Count(ch => ch == '⭐'), 1, 3),
                        PlayedAt = r.PlayedAt
                    }).ToList();
                    if (records.Count > 0) await target.InsertAllAsync(records).ConfigureAwait(false);
                    AppLog.Info($"Migration : {records.Count} ancienne(s) statistique(s) importée(s).");
                }
                finally
                {
                    await legacy.CloseAsync().ConfigureAwait(false);
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "Migration des anciennes statistiques");
        }
        finally
        {
            Preferences.Default.Set(LegacyMigratedKey, true);
        }
    }
}
