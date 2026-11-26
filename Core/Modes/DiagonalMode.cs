using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Modes;

/// <summary>Sudoku X : les deux grandes diagonales doivent aussi contenir 1 à 9.</summary>
public sealed class DiagonalMode : GameModeBase
{
    public override GameModeId Id => GameModeId.SudokuX;
    public override string Name => "Sudoku X";
    public override string Icon => "✖️";
    public override string AccentHex => "#3E7CB1";
    public override string Tagline => "Les diagonales comptent aussi";
    public override string Description =>
        "Règles classiques, plus une contrainte : les deux grandes diagonales (surlignées) doivent elles aussi " +
        "contenir chaque chiffre de 1 à 9 une seule fois. Les indices expliquent aussi les déductions sur les diagonales.";
    public override double ScoreMultiplier => 1.3;

    public override BoardLayout GetLayout(Difficulty difficulty) => BoardLayout.Diagonal9;
}
