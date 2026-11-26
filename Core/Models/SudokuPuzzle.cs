namespace SudokuPouet.Core.Models;

/// <summary>Une grille de départ et sa solution unique.</summary>
public sealed class SudokuPuzzle
{
    public BoardLayout Layout { get; }
    public int[] Givens { get; }
    public int[] Solution { get; }

    public int ClueCount => Givens.Count(v => v != 0);

    public SudokuPuzzle(BoardLayout layout, int[] givens, int[] solution)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(givens);
        ArgumentNullException.ThrowIfNull(solution);
        if (givens.Length != layout.CellCount || solution.Length != layout.CellCount)
            throw new ArgumentException("La taille de la grille ne correspond pas à sa disposition.");

        Layout = layout;
        Givens = (int[])givens.Clone();
        Solution = (int[])solution.Clone();
    }
}
