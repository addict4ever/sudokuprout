using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Modes;

/// <summary>Une grille par jour, identique pour tout le monde (graine = date). La difficulté suit le jour de la semaine.</summary>
public sealed class DailyMode : GameModeBase
{
    public override GameModeId Id => GameModeId.Quotidien;
    public override string Name => "Défi du jour";
    public override string Icon => "📅";
    public override string AccentHex => "#F2A541";
    public override string Tagline => "Une grille unique chaque jour";
    public override string Description =>
        "Chaque jour, une nouvelle grille, la même pour tout le monde. La difficulté monte au fil de la semaine " +
        "(facile le lundi, expert le dimanche). Réussis-la chaque jour pour faire grandir ta série 🔥.";
    public override bool UsesDifficulty => false;
    public override bool IsDaily => true;
    public override double ScoreMultiplier => 1.2;

    public override Difficulty ResolveDifficulty(Difficulty requested) => DailyChallenge.Today().Difficulty;
    public override int? GetSeed() => DailyChallenge.Today().Seed;
}

/// <summary>Calcule la grille du jour (clé, graine, difficulté).</summary>
public static class DailyChallenge
{
    public sealed record Info(string Key, int Seed, Difficulty Difficulty, DateTime Date);

    public static Info Today() => ForDate(DateTime.Today);

    public static Info ForDate(DateTime date)
    {
        var d = date.Date;
        int seed = d.Year * 10000 + d.Month * 100 + d.Day;
        var difficulty = d.DayOfWeek switch
        {
            DayOfWeek.Monday or DayOfWeek.Tuesday => Difficulty.Facile,
            DayOfWeek.Wednesday or DayOfWeek.Thursday => Difficulty.Moyen,
            DayOfWeek.Friday or DayOfWeek.Saturday => Difficulty.Difficile,
            _ => Difficulty.Expert
        };
        return new Info(d.ToString("yyyy-MM-dd"), seed, difficulty, d);
    }
}
