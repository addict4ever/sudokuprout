using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Engine;

/// <summary>
/// Génère des grilles à solution UNIQUE dont la difficulté est vérifiée :
///  - Débutant / Facile / Moyen : résolubles uniquement par logique simple (singletons) ;
///  - Difficile / Expert : on cherche des grilles qui exigent des techniques plus avancées.
/// </summary>
public static class SudokuGenerator
{
    public static int TargetClues(BoardLayout layout, Difficulty difficulty)
    {
        int[] table = layout.Size switch
        {
            4 => new[] { 10, 8, 7, 6, 5 },
            6 => new[] { 22, 18, 15, 13, 12 },
            _ => new[] { 46, 38, 32, 28, 24 }
        };
        return table[(int)difficulty];
    }

    public static SudokuPuzzle Generate(BoardLayout layout, Difficulty difficulty, Random? rng = null, CancellationToken ct = default)
    {
        rng ??= new Random();
        int target = TargetClues(layout, difficulty);
        bool requireSingles = difficulty <= Difficulty.Moyen;
        bool preferHard = difficulty >= Difficulty.Difficile && layout.Size == 9;
        int attempts = preferHard ? 6 : 1;

        SudokuPuzzle? best = null;
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            var solution = SudokuSolver.GenerateFilled(layout, rng);
            var givens = Dig(layout, solution, target, requireSingles, symmetric: layout.Size == 9 && difficulty < Difficulty.Expert, rng, ct);
            var candidate = new SudokuPuzzle(layout, givens, solution);

            if (!preferHard) return candidate;
            if (!LogicSolver.SolvableWithSingles(layout, givens)) return candidate;
            if (best == null || candidate.ClueCount < best.ClueCount) best = candidate;
        }
        return best!;
    }

    private static int[] Dig(BoardLayout layout, int[] solution, int target, bool requireSingles, bool symmetric, Random rng, CancellationToken ct)
    {
        var puzzle = (int[])solution.Clone();
        int clues = puzzle.Length;
        var order = Enumerable.Range(0, puzzle.Length).ToArray();
        SudokuSolver.Shuffle(order, rng);

        foreach (var i in order)
        {
            if (clues <= target) break;
            if (puzzle[i] == 0) continue;
            ct.ThrowIfCancellationRequested();

            int j = symmetric ? puzzle.Length - 1 - i : i;
            int vi = puzzle[i], vj = puzzle[j];
            puzzle[i] = 0;
            puzzle[j] = 0;
            int removed = (j != i && vj != 0) ? 2 : 1;

            bool ok = SudokuSolver.CountSolutions(layout, puzzle, 2) == 1
                      && (!requireSingles || LogicSolver.SolvableWithSingles(layout, puzzle));
            if (ok)
            {
                clues -= removed;
            }
            else
            {
                puzzle[i] = vi;
                puzzle[j] = vj;
            }
        }
        return puzzle;
    }

    /// <summary>Estime la difficulté d'une grille importée.</summary>
    public static Difficulty Estimate(BoardLayout layout, int[] givens)
    {
        int clues = givens.Count(v => v != 0);
        bool singles = LogicSolver.SolvableWithSingles(layout, givens);
        if (!singles) return clues <= TargetClues(layout, Difficulty.Expert) + 2 ? Difficulty.Expert : Difficulty.Difficile;
        for (int d = 0; d < 3; d++)
            if (clues >= TargetClues(layout, (Difficulty)d)) return (Difficulty)d;
        return Difficulty.Moyen;
    }
}
