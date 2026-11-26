namespace SudokuPouet.Core.Modes;

/// <summary>Le sudoku traditionnel 9×9.</summary>
public sealed class ClassicMode : GameModeBase
{
    public override GameModeId Id => GameModeId.Classique;
    public override string Name => "Classique";
    public override string Icon => "🧩";
    public override string Tagline => "Le sudoku pur, à ton rythme";
    public override string Description =>
        "Remplis la grille 9×9 pour que chaque ligne, colonne et bloc 3×3 contienne les chiffres 1 à 9 une seule fois. " +
        "Indices, notes et vérification sont disponibles, mais ils réduisent le score.";
}
