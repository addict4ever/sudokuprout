using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Modes;

/// <summary>
/// Compte à rebours : le temps de départ dépend du nombre de cases à remplir.
/// Bonne réponse = +5 s, erreur = −15 s. À zéro, la partie est perdue.
/// </summary>
public sealed class ChronoMode : GameModeBase
{
    private const int CorrectBonus = 5;
    private const int WrongPenalty = 15;

    public override GameModeId Id => GameModeId.Chrono;
    public override string Name => "Chrono";
    public override string Icon => "⏱️";
    public override string AccentHex => "#E8833A";
    public override string Tagline => "Course contre la montre";
    public override string Description =>
        $"Un compte à rebours démarre selon la taille de la grille. Chaque bonne réponse rapporte +{CorrectBonus} s, " +
        $"chaque erreur coûte −{WrongPenalty} s. Si le temps tombe à zéro, c'est perdu. Le temps restant donne des points bonus.";
    public override bool? ForceShowErrors => true;
    public override double ScoreMultiplier => 1.3;

    public static int SecondsPerCell(Difficulty d) => ByDifficulty(d, 20, 16, 14, 13, 12);

    public override IReadOnlyList<string> RuleChips(Difficulty difficulty)
    {
        var chips = base.RuleChips(difficulty).ToList();
        chips.Insert(1, $"⏱ ~{SecondsPerCell(difficulty)} s / case");
        return chips;
    }

    public override void OnStart(GameSession s)
    {
        s.CountdownRemaining = s.EmptyCount * SecondsPerCell(s.Difficulty);
    }

    public override void OnTick(GameSession s)
    {
        if (s.CountdownRemaining < 0) return;
        s.CountdownRemaining--;
        if (s.CountdownRemaining == 30 && !s.ModeData.LowTimeWarned)
        {
            s.ModeData.LowTimeWarned = true;
            s.RaiseMessage("⚠️ Plus que 30 secondes !", MessageKind.Warning);
        }
        if (s.CountdownRemaining <= 0)
        {
            s.CountdownRemaining = 0;
            s.Lose("⏰ Temps écoulé !");
        }
    }

    public override void OnCorrectEntry(GameSession s, int index) => s.CountdownRemaining += CorrectBonus;

    public override void OnWrongEntry(GameSession s, int index)
    {
        s.CountdownRemaining = Math.Max(0, s.CountdownRemaining - WrongPenalty);
        s.RaiseMessage($"−{WrongPenalty} s !", MessageKind.Danger);
        if (s.CountdownRemaining == 0) s.Lose("⏰ Temps écoulé !");
    }

    public override int BonusOnWin(GameSession s) => Math.Max(0, s.CountdownRemaining) * 3;
}
