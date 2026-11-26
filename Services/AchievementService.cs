using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;
using SudokuPouet.Core.Modes;

namespace SudokuPouet.Services;

public sealed record AchievementContext(GameResult Result, StatsSummary Stats);

public sealed record AchievementDefinition(string Key, string Icon, string Title, string Description, Func<AchievementContext, bool> Condition);

public interface IAchievementService
{
    IReadOnlyList<AchievementDefinition> All { get; }
    Task<Dictionary<string, DateTime>> GetUnlockedAsync();
    Task<List<AchievementDefinition>> EvaluateAsync(GameResult result, StatsSummary stats);
    Task ResetAsync();
}

/// <summary>Succès à débloquer. Ajouter un badge = ajouter une ligne dans la liste.</summary>
public sealed class AchievementService : IAchievementService
{
    private readonly AppDatabase _db;

    private static bool WonIn(AchievementContext c, GameModeId mode) => c.Result.Won && c.Result.ModeId == mode.ToString();

    public IReadOnlyList<AchievementDefinition> All { get; } = new List<AchievementDefinition>
    {
        new("first_win", "🥇", "Premier pas", "Gagner ta première partie.", c => c.Result.Won),
        new("perfect", "💎", "Sans faute", "Gagner sans erreur ni indice.", c => c.Result.Won && c.Result.Errors == 0 && c.Result.Hints == 0),
        new("lightning", "⚡", "Éclair", "Finir une grille 9×9 Moyen (ou plus) en moins de 5 minutes.",
            c => c.Result.Won && c.Result.BoardSize == 9 && c.Result.Difficulty >= Difficulty.Moyen && c.Result.TimeSeconds <= 300),
        new("expert", "🎓", "Maître", "Gagner une grille Expert.", c => c.Result.Won && c.Result.Difficulty == Difficulty.Expert && c.Result.BoardSize == 9),
        new("daily_3", "🔥", "Régulier", "Réussir le défi du jour 3 jours de suite.", c => c.Stats.CurrentDailyStreak >= 3),
        new("daily_7", "🌋", "Assidu", "Réussir le défi du jour 7 jours de suite.", c => c.Stats.CurrentDailyStreak >= 7),
        new("chrono", "⏱️", "Contre la montre", "Gagner en mode Chrono.", c => WonIn(c, GameModeId.Chrono)),
        new("demineur", "💣", "Démineur", "Gagner en mode Explosif.", c => WonIn(c, GameModeId.Explosif)),
        new("elephant", "🐘", "Mémoire d'éléphant", "Gagner en mode Invisible sans coup d'œil.", c => WonIn(c, GameModeId.Invisible) && c.Result.PeeksUsed == 0),
        new("sherlock", "🕵️", "Sherlock", "Résoudre une Énigme dès la première validation.", c => WonIn(c, GameModeId.Enigme) && c.Result.ValidationsUsed == 1),
        new("survivor", "🛡️", "Survivant", "Gagner en Survie sans perdre une seule vie.", c => WonIn(c, GameModeId.Survie) && c.Result.LivesLost == 0),
        new("fog", "🔦", "Phare dans la brume", "Gagner en mode Brouillard.", c => WonIn(c, GameModeId.Brouillard)),
        new("cross", "✖️", "Croisé", "Gagner un Sudoku X.", c => WonIn(c, GameModeId.SudokuX)),
        new("zen", "🧘", "Sérénité", "Terminer une grille en mode Zen.", c => WonIn(c, GameModeId.Zen)),
        new("kid", "🧸", "Petit génie", "Gagner en mode Enfants.", c => WonIn(c, GameModeId.Enfants)),
        new("all_modes", "🌈", "Touche-à-tout", "Gagner dans 8 modes différents.", c => c.Stats.DistinctModesWon >= 8),
        new("wins_10", "🔟", "Habitué", "Gagner 10 parties.", c => c.Stats.Won >= 10),
        new("wins_50", "🏆", "Accro", "Gagner 50 parties.", c => c.Stats.Won >= 50),
    };

    public AchievementService(AppDatabase db) => _db = db;

    public async Task<Dictionary<string, DateTime>> GetUnlockedAsync()
    {
        var db = await _db.GetAsync().ConfigureAwait(false);
        var rows = await db.Table<AchievementEntity>().ToListAsync().ConfigureAwait(false);
        return rows.GroupBy(r => r.Key).ToDictionary(g => g.Key, g => g.First().UnlockedAt);
    }

    public async Task<List<AchievementDefinition>> EvaluateAsync(GameResult result, StatsSummary stats)
    {
        var unlocked = await GetUnlockedAsync().ConfigureAwait(false);
        var context = new AchievementContext(result, stats);
        var newly = new List<AchievementDefinition>();

        foreach (var def in All)
        {
            if (unlocked.ContainsKey(def.Key)) continue;
            bool ok;
            try { ok = def.Condition(context); }
            catch (Exception ex) { AppLog.Error(ex, $"Succès {def.Key}"); ok = false; }
            if (ok) newly.Add(def);
        }

        if (newly.Count > 0)
        {
            var db = await _db.GetAsync().ConfigureAwait(false);
            foreach (var def in newly)
                await db.InsertOrReplaceAsync(new AchievementEntity { Key = def.Key, UnlockedAt = DateTime.Now }).ConfigureAwait(false);
        }
        return newly;
    }

    public async Task ResetAsync()
    {
        var db = await _db.GetAsync().ConfigureAwait(false);
        await db.DeleteAllAsync<AchievementEntity>().ConfigureAwait(false);
    }
}
