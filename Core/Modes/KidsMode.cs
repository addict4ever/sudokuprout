using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Modes;

/// <summary>Petites grilles 4×4 (puis 6×6) très colorées, indices gratuits, encouragements.</summary>
public sealed class KidsMode : GameModeBase
{
    private static readonly string[] Cheers = { "Bravo ! 🌟", "Super ! 🎈", "Génial ! 🦄", "Trop fort ! 🚀", "Bien joué ! 🍭" };

    public override GameModeId Id => GameModeId.Enfants;
    public override string Name => "Enfants";
    public override string Icon => "🧸";
    public override string AccentHex => "#FF8FB1";
    public override string Tagline => "Petites grilles colorées";
    public override string Description =>
        "Pour apprendre en s'amusant : grilles 4×4 (Débutant, Facile) ou 6×6 (Moyen et plus), chiffres en couleurs, " +
        "grandes cases, indices gratuits et illimités. Pas de vies, pas de stress, juste des étoiles à gagner !";
    public override bool IsKids => true;
    public override bool? ForceShowErrors => true;
    public override bool HintsArePenalized => false;
    public override double ScoreMultiplier => 0.5;

    public override BoardLayout GetLayout(Difficulty d) => d <= Difficulty.Facile ? BoardLayout.Four : BoardLayout.Six;

    public override void OnCorrectEntry(GameSession s, int index)
    {
        if (s.ModeData.CorrectStreak > 0 && s.ModeData.CorrectStreak % 3 == 0)
            s.RaiseMessage(Cheers[s.Random.Next(Cheers.Length)], MessageKind.Success);
    }

    public override void OnWrongEntry(GameSession s, int index) =>
        s.RaiseMessage("Presque ! Essaie un autre chiffre 🙂", MessageKind.Info);
}
