using System.Globalization;
using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;
using SudokuPouet.Core.Modes;

namespace SudokuPouet.Services;

public sealed record ModeStat(string ModeId, int Played, int Won);

public sealed class StatsSummary
{
    public int Played { get; init; }
    public int Won { get; init; }
    public int Lost { get; init; }
    public int Abandoned { get; init; }
    public double WinRate => Played == 0 ? 0 : Won * 100.0 / Played;
    public long TotalSeconds { get; init; }
    public int BestScore { get; init; }
    public int? AverageWinSeconds { get; init; }
    public int PerfectWins { get; init; }
    public int TotalStars { get; init; }
    public int DistinctModesWon { get; init; }
    public int CurrentWinStreak { get; init; }
    public int CurrentDailyStreak { get; init; }
    public int BestDailyStreak { get; init; }
    public IReadOnlyDictionary<Difficulty, int> BestTimes { get; init; } = new Dictionary<Difficulty, int>();
    public IReadOnlyList<ModeStat> PerMode { get; init; } = Array.Empty<ModeStat>();
}

public interface IStatsService
{
    Task<GameRecordEntity> RecordAsync(GameResult result);
    Task<StatsSummary> GetSummaryAsync(string? modeFilter = null);
    Task<List<GameRecordEntity>> GetHistoryAsync(string? modeFilter = null, int limit = 60);
    Task<bool> HasCompletedDailyAsync(string dailyKey);
    Task ClearAsync();
}

public sealed class StatsService : IStatsService
{
    private readonly AppDatabase _db;

    public StatsService(AppDatabase db) => _db = db;

    public async Task<GameRecordEntity> RecordAsync(GameResult r)
    {
        var record = new GameRecordEntity
        {
            ModeId = r.ModeId,
            Difficulty = r.Difficulty.ToString(),
            BoardSize = r.BoardSize,
            Status = r.Status.ToString(),
            Won = r.Won,
            TimeSeconds = r.TimeSeconds,
            Errors = r.Errors,
            Hints = r.Hints,
            Score = r.Score,
            Stars = r.Stars,
            DailyKey = r.IsDaily ? r.DailyKey : "",
            PlayedAt = DateTime.Now
        };
        var db = await _db.GetAsync().ConfigureAwait(false);
        await db.InsertAsync(record).ConfigureAwait(false);
        return record;
    }

    public async Task<List<GameRecordEntity>> GetHistoryAsync(string? modeFilter = null, int limit = 60)
    {
        var db = await _db.GetAsync().ConfigureAwait(false);
        var query = db.Table<GameRecordEntity>();
        if (!string.IsNullOrEmpty(modeFilter)) query = query.Where(r => r.ModeId == modeFilter);
        return await query.OrderByDescending(r => r.PlayedAt).Take(limit).ToListAsync().ConfigureAwait(false);
    }

    public async Task<bool> HasCompletedDailyAsync(string dailyKey)
    {
        var db = await _db.GetAsync().ConfigureAwait(false);
        int count = await db.Table<GameRecordEntity>()
            .Where(r => r.DailyKey == dailyKey && r.Won == true)
            .CountAsync().ConfigureAwait(false);
        return count > 0;
    }

    public async Task<StatsSummary> GetSummaryAsync(string? modeFilter = null)
    {
        var db = await _db.GetAsync().ConfigureAwait(false);
        var all = await db.Table<GameRecordEntity>().ToListAsync().ConfigureAwait(false);
        var records = string.IsNullOrEmpty(modeFilter) ? all : all.Where(r => r.ModeId == modeFilter).ToList();
        var wins = records.Where(r => r.Won).ToList();

        var bestTimes = new Dictionary<Difficulty, int>();
        foreach (var g in wins.Where(w => w.BoardSize == 9).GroupBy(w => DifficultyExtensions.Parse(w.Difficulty)))
            bestTimes[g.Key] = g.Min(w => w.TimeSeconds);

        int winStreak = 0;
        foreach (var r in records.OrderByDescending(r => r.PlayedAt))
        {
            if (!r.Won) break;
            winStreak++;
        }

        var (current, best) = ComputeDailyStreaks(all);

        return new StatsSummary
        {
            Played = records.Count,
            Won = wins.Count,
            Lost = records.Count(r => r.Status == nameof(GameStatus.Lost)),
            Abandoned = records.Count(r => r.Status == nameof(GameStatus.Revealed)),
            TotalSeconds = records.Sum(r => (long)r.TimeSeconds),
            BestScore = records.Count == 0 ? 0 : records.Max(r => r.Score),
            AverageWinSeconds = wins.Count == 0 ? null : (int)wins.Average(w => w.TimeSeconds),
            PerfectWins = wins.Count(w => w.Errors == 0 && w.Hints == 0),
            TotalStars = wins.Sum(w => w.Stars),
            DistinctModesWon = all.Where(r => r.Won).Select(r => r.ModeId).Distinct().Count(),
            CurrentWinStreak = winStreak,
            CurrentDailyStreak = current,
            BestDailyStreak = best,
            BestTimes = bestTimes,
            PerMode = GameModeCatalog.All
                .Select(m => new ModeStat(m.Id.ToString(),
                    all.Count(r => r.ModeId == m.Id.ToString()),
                    all.Count(r => r.ModeId == m.Id.ToString() && r.Won)))
                .ToList()
        };
    }

    private static (int current, int best) ComputeDailyStreaks(IEnumerable<GameRecordEntity> all)
    {
        var days = all.Where(r => r.Won && !string.IsNullOrEmpty(r.DailyKey))
            .Select(r => DateTime.TryParseExact(r.DailyKey, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : (DateTime?)null)
            .Where(d => d.HasValue)
            .Select(d => d!.Value.Date)
            .Distinct()
            .OrderBy(d => d)
            .ToList();
        if (days.Count == 0) return (0, 0);

        int best = 1, run = 1;
        for (int i = 1; i < days.Count; i++)
        {
            run = (days[i] - days[i - 1]).TotalDays == 1 ? run + 1 : 1;
            best = Math.Max(best, run);
        }

        var set = days.ToHashSet();
        var cursor = DateTime.Today;
        if (!set.Contains(cursor)) cursor = cursor.AddDays(-1);
        int current = 0;
        while (set.Contains(cursor))
        {
            current++;
            cursor = cursor.AddDays(-1);
        }
        return (current, best);
    }

    public async Task ClearAsync()
    {
        var db = await _db.GetAsync().ConfigureAwait(false);
        await db.DeleteAllAsync<GameRecordEntity>().ConfigureAwait(false);
    }
}
