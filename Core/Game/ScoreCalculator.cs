using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Game;

/// <summary>
/// Calcul du score et des étoiles, centralisé et cohérent.
/// Score = base(difficulté) × multiplicateur(mode) − pénalités (erreurs, indices, temps) + bonus du mode.
/// </summary>
public static class ScoreCalculator
{
    public static int BasePoints(Difficulty d) => d switch
    {
        Difficulty.Debutant => 500,
        Difficulty.Facile => 1000,
        Difficulty.Moyen => 2000,
        Difficulty.Difficile => 3500,
        Difficulty.Expert => 5000,
        _ => 1000
    };

    /// <summary>Temps « de référence » en secondes.</summary>
    public static int ParSeconds(int size, Difficulty d)
    {
        int[] minutes9 = { 6, 9, 14, 20, 28 };
        int[] seconds6 = { 120, 180, 240, 300, 360 };
        int[] seconds4 = { 60, 80, 100, 120, 150 };
        return size switch
        {
            4 => seconds4[(int)d],
            6 => seconds6[(int)d],
            _ => minutes9[(int)d] * 60
        };
    }

    public static int Compute(GameSession s)
    {
        if (!s.Mode.HasScore) return 0;

        double baseScore = BasePoints(s.Difficulty) * s.Mode.ScoreMultiplier;
        if (s.Layout.Size == 6) baseScore *= 0.6;
        if (s.Layout.Size == 4) baseScore *= 0.35;

        double errorPenalty = s.Errors * baseScore * 0.04;
        double hintPenalty = s.Mode.HintsArePenalized ? s.HintsUsed * baseScore * 0.06 : 0;

        int par = ParSeconds(s.Layout.Size, s.Difficulty);
        double over = Math.Max(0, s.ElapsedSeconds - par) / (double)par;
        double timePenalty = Math.Min(0.5, over * 0.3) * baseScore;

        double score = baseScore - errorPenalty - hintPenalty - timePenalty + s.BonusPoints;
        if (s.Status == GameStatus.Won) score += s.Mode.BonusOnWin(s);
        return (int)Math.Max(0, Math.Round(score));
    }

    public static int Stars(GameSession s)
    {
        if (s.Status != GameStatus.Won) return 0;
        int stars = 3;
        int penalizedHints = s.Mode.HintsArePenalized ? s.HintsUsed : 0;
        if (s.Errors > 0 || penalizedHints > 0) stars--;
        if (s.Errors > 3 || penalizedHints > 2) stars--;
        if (s.Mode.ShowTimer && s.ElapsedSeconds > ParSeconds(s.Layout.Size, s.Difficulty) * 1.5) stars--;
        return Math.Clamp(stars, 1, 3);
    }

    public static string StarsText(int stars) => stars <= 0 ? "—" : new string('★', stars) + new string('☆', 3 - stars);
}
