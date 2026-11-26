using SudokuPouet.Core.Game;

namespace SudokuPouet.Services;

public sealed record SavedGameInfo(string ModeId, string Difficulty, int Progress, int ElapsedSeconds, int BoardSize, DateTime SavedAt);

public interface IGameRepository
{
    Task SaveAsync(GameSnapshot snapshot);
    Task<GameSnapshot?> LoadAsync();
    Task<SavedGameInfo?> GetInfoAsync();
    Task DeleteAsync();
}

/// <summary>Sauvegarde de la partie en cours. Les écritures sont sérialisées (pas de conflit si on joue vite).</summary>
public sealed class GameRepository : IGameRepository
{
    private readonly AppDatabase _db;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private DateTime _lastDeleteAt = DateTime.MinValue;

    public GameRepository(AppDatabase db) => _db = db;

    public async Task SaveAsync(GameSnapshot snapshot)
    {
        var json = snapshot.ToJson();
        int progress = 0;
        int toFill = snapshot.Givens.Count(v => v == 0);
        if (toFill > 0)
        {
            int filled = 0;
            for (int i = 0; i < snapshot.Values.Length; i++)
                if (snapshot.Givens[i] == 0 && snapshot.Values[i] != 0) filled++;
            progress = (int)Math.Round(filled * 100.0 / toFill);
        }

        var entity = new SavedGameEntity
        {
            Id = 1,
            Json = json,
            ModeId = snapshot.ModeId,
            Difficulty = snapshot.Difficulty,
            Progress = progress,
            ElapsedSeconds = snapshot.ElapsedSeconds,
            BoardSize = snapshot.Size,
            SavedAt = DateTime.Now
        };

        await _writeLock.WaitAsync().ConfigureAwait(false);
        try
        {
            // Une sauvegarde partie en arrière-plan AVANT la fin de partie ne doit pas « ressusciter » la grille terminée.
            if (snapshot.SavedAt <= _lastDeleteAt) return;
            var db = await _db.GetAsync().ConfigureAwait(false);
            await db.InsertOrReplaceAsync(entity).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<GameSnapshot?> LoadAsync()
    {
        var db = await _db.GetAsync().ConfigureAwait(false);
        var entity = await db.FindAsync<SavedGameEntity>(1).ConfigureAwait(false);
        if (entity == null) return null;

        try
        {
            var snap = GameSnapshot.FromJson(entity.Json);
            if (snap == null || !snap.IsValid(out var reason))
            {
                AppLog.Warn("Sauvegarde corrompue ignorée : " + (snap == null ? "JSON vide" : "invalide"));
                await DeleteAsync().ConfigureAwait(false);
                return null;
            }
            return snap;
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "Lecture de la sauvegarde");
            await DeleteAsync().ConfigureAwait(false);
            return null;
        }
    }

    public async Task<SavedGameInfo?> GetInfoAsync()
    {
        var db = await _db.GetAsync().ConfigureAwait(false);
        var e = await db.FindAsync<SavedGameEntity>(1).ConfigureAwait(false);
        return e == null || string.IsNullOrWhiteSpace(e.Json)
            ? null
            : new SavedGameInfo(e.ModeId, e.Difficulty, e.Progress, e.ElapsedSeconds, e.BoardSize, e.SavedAt);
    }

    public async Task DeleteAsync()
    {
        await _writeLock.WaitAsync().ConfigureAwait(false);
        try
        {
            _lastDeleteAt = DateTime.Now;
            var db = await _db.GetAsync().ConfigureAwait(false);
            await db.DeleteAllAsync<SavedGameEntity>().ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }
}
