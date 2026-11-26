using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Modes;

/// <summary>Chaque erreur coûte une vie. Plus la difficulté est haute, moins tu as de vies.</summary>
public sealed class SurvivalMode : GameModeBase
{
    public override GameModeId Id => GameModeId.Survie;
    public override string Name => "Survie";
    public override string Icon => "❤️";
    public override string AccentHex => "#D6336C";
    public override string Tagline => "Chaque erreur coûte une vie";
    public override string Description =>
        "Tu commences avec un nombre limité de vies (5 en Débutant, 1 seule en Expert). " +
        "Chaque mauvais chiffre en retire une. Plus de vies = partie perdue. Les vies restantes rapportent des points.";
    public override bool? ForceShowErrors => true;
    public override double ScoreMultiplier => 1.3;

    public override int GetMaxLives(Difficulty d) => ByDifficulty(d, 5, 4, 3, 2, 1);

    public override void OnWrongEntry(GameSession s, int index) => s.LoseLife("💔 Mauvais chiffre !");

    public override int BonusOnWin(GameSession s) => s.Lives * 200;
}
