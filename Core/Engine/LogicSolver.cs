using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Engine;

/// <summary>
/// Résolution « humaine » limitée aux singletons (nu et caché).
/// Sert à vérifier qu'une grille facile se résout sans deviner, et qu'une grille difficile demande plus.
/// </summary>
public static class LogicSolver
{
    public static bool SolvableWithSingles(BoardLayout layout, int[] puzzle) => SolveWithSingles(layout, puzzle, out _);

    public static bool SolveWithSingles(BoardLayout layout, int[] puzzle, out int steps)
    {
        var g = (int[])puzzle.Clone();
        steps = 0;
        bool progress = true;

        while (progress)
        {
            progress = false;

            // Singletons nus : une case n'a qu'un seul candidat
            for (int i = 0; i < g.Length; i++)
            {
                if (g[i] != 0) continue;
                int mask = SudokuSolver.Candidates(layout, g, i);
                if (mask == 0) return false;
                if (SudokuSolver.BitCount(mask) == 1)
                {
                    g[i] = SudokuSolver.SingleDigit(mask);
                    steps++;
                    progress = true;
                }
            }

            // Singletons cachés : un chiffre n'a qu'une place dans une unité
            foreach (var unit in layout.Units)
            {
                for (int d = 1; d <= layout.Size; d++)
                {
                    int bit = 1 << d;
                    int place = -1, places = 0;
                    bool present = false;
                    foreach (var i in unit)
                    {
                        if (g[i] == d) { present = true; break; }
                        if (g[i] == 0 && (SudokuSolver.Candidates(layout, g, i) & bit) != 0)
                        {
                            places++;
                            place = i;
                        }
                    }
                    if (present) continue;
                    if (places == 0) return false;
                    if (places == 1)
                    {
                        g[place] = d;
                        steps++;
                        progress = true;
                    }
                }
            }
        }

        return g.All(v => v != 0);
    }
}
