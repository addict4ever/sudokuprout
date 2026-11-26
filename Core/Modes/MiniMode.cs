using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Modes;

/// <summary>Grille 6×6 (blocs 2×3) pour une partie express.</summary>
public sealed class MiniMode : GameModeBase
{
    public override GameModeId Id => GameModeId.Mini;
    public override string Name => "Mini 6×6";
    public override string Icon => "🔹";
    public override string AccentHex => "#00A3C4";
    public override string Tagline => "Une partie express";
    public override string Description =>
        "Une grille 6×6 avec des blocs de 2×3 : chiffres de 1 à 6. Parfait pour une pause de deux minutes, " +
        "avec toutes les aides du mode classique.";
    public override double ScoreMultiplier => 1.0;

    public override BoardLayout GetLayout(Difficulty difficulty) => BoardLayout.Six;
}
