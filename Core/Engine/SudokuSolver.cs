using System.Numerics;
using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Engine;

/// <summary>
/// Solveur par retour arrière avec masques de bits et heuristique MRV
/// (on essaie toujours la case qui a le moins de candidats). Fonctionne pour toute <see cref="BoardLayout"/>.
/// </summary>
public static class SudokuSolver
{
    public static int Candidates(BoardLayout layout, int[] grid, int index)
    {
        int used = 0;
        foreach (var p in layout.Peers[index])
        {
            int v = grid[p];
            if (v != 0) used |= 1 << v;
        }
        return layout.AllMask & ~used;
    }

    public static int BitCount(int mask) => BitOperations.PopCount((uint)mask);

    public static int SingleDigit(int mask) => BitOperations.TrailingZeroCount(mask);

    public static IEnumerable<int> Digits(int mask)
    {
        for (int d = 1; d < 32; d++)
            if ((mask & (1 << d)) != 0) yield return d;
    }

    /// <summary>Vrai si aucune unité ne contient deux fois le même chiffre.</summary>
    public static bool IsConsistent(BoardLayout layout, int[] grid)
    {
        foreach (var unit in layout.Units)
        {
            int seen = 0;
            foreach (var i in unit)
            {
                int v = grid[i];
                if (v == 0) continue;
                if (v < 0 || v > layout.Size) return false;
                int bit = 1 << v;
                if ((seen & bit) != 0) return false;
                seen |= bit;
            }
        }
        return true;
    }

    /// <summary>Compte les solutions jusqu'à <paramref name="limit"/> (2 suffit pour tester l'unicité).</summary>
    public static int CountSolutions(BoardLayout layout, int[] grid, int limit = 2)
    {
        if (!IsConsistent(layout, grid)) return 0;
        var work = (int[])grid.Clone();
        int count = 0;
        Search(layout, work, ref count, limit, null, null);
        return count;
    }

    public static int[]? Solve(BoardLayout layout, int[] grid)
    {
        if (!IsConsistent(layout, grid)) return null;
        var work = (int[])grid.Clone();
        var solution = new int[work.Length];
        int count = 0;
        Search(layout, work, ref count, 1, solution, null);
        return count > 0 ? solution : null;
    }

    /// <summary>Génère une grille complète aléatoire (et reproductible si <paramref name="rng"/> est initialisé avec une graine).</summary>
    public static int[] GenerateFilled(BoardLayout layout, Random rng)
    {
        var work = new int[layout.CellCount];
        var solution = new int[layout.CellCount];
        int count = 0;
        Search(layout, work, ref count, 1, solution, rng);
        if (count == 0) throw new InvalidOperationException("Impossible de générer une grille complète.");
        return solution;
    }

    private static void Search(BoardLayout layout, int[] g, ref int count, int limit, int[]? firstSolution, Random? rng)
    {
        if (count >= limit) return;

        int best = -1, bestMask = 0, bestCount = int.MaxValue;
        for (int i = 0; i < g.Length; i++)
        {
            if (g[i] != 0) continue;
            int mask = Candidates(layout, g, i);
            int c = BitCount(mask);
            if (c == 0) return; // impasse
            if (c < bestCount)
            {
                best = i; bestMask = mask; bestCount = c;
                if (c == 1) break;
            }
        }

        if (best < 0)
        {
            count++;
            if (count == 1 && firstSolution != null) Array.Copy(g, firstSolution, g.Length);
            return;
        }

        var digits = Digits(bestMask).ToArray();
        if (rng != null) Shuffle(digits, rng);

        foreach (var d in digits)
        {
            g[best] = d;
            Search(layout, g, ref count, limit, firstSolution, rng);
            if (count >= limit) { g[best] = 0; return; }
        }
        g[best] = 0;
    }

    public static void Shuffle<T>(IList<T> list, Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
