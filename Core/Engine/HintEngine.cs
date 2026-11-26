using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Engine;

public enum HintKind { WrongValue, NakedSingle, HiddenSingle, Reveal }

public sealed class HintResult
{
    public required HintKind Kind { get; init; }
    public required int Index { get; init; }
    public required int Digit { get; init; }
    public required string Title { get; init; }
    public required string Explanation { get; init; }
    public int[] Highlight { get; init; } = Array.Empty<int>();
}

/// <summary>
/// Trouve le prochain coup logique et l'explique, comme un professeur :
/// 1. signale d'abord une erreur éventuelle ;
/// 2. cherche un singleton nu (une seule possibilité dans la case) ;
/// 3. cherche un singleton caché (un chiffre n'a qu'une place dans une ligne/colonne/bloc) ;
/// 4. sinon révèle une case.
/// </summary>
public static class HintEngine
{
    public static HintResult? FindHint(BoardLayout layout, int[] values, int[] solution, bool[] given, int? preferIndex)
    {
        // 1. Erreur
        for (int i = 0; i < values.Length; i++)
        {
            if (!given[i] && values[i] != 0 && values[i] != solution[i])
            {
                return new HintResult
                {
                    Kind = HintKind.WrongValue,
                    Index = i,
                    Digit = 0,
                    Title = "Oups, une erreur !",
                    Explanation = $"Le {values[i]} de cette case est incorrect. Je l'efface pour toi.",
                    Highlight = new[] { i }
                };
            }
        }

        // 2. Singleton nu (priorité à la case sélectionnée)
        int? naked = null;
        if (preferIndex is int p && values[p] == 0 && SudokuSolver.BitCount(SudokuSolver.Candidates(layout, values, p)) == 1)
            naked = p;
        if (naked == null)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] != 0) continue;
                if (SudokuSolver.BitCount(SudokuSolver.Candidates(layout, values, i)) == 1) { naked = i; break; }
            }
        }
        if (naked is int n)
        {
            int digit = SudokuSolver.SingleDigit(SudokuSolver.Candidates(layout, values, n));
            if (digit == solution[n])
            {
                return new HintResult
                {
                    Kind = HintKind.NakedSingle,
                    Index = n,
                    Digit = digit,
                    Title = "Singleton nu",
                    Explanation = $"Seul le {digit} peut aller ici : tous les autres chiffres sont déjà dans sa ligne, sa colonne ou son bloc.",
                    Highlight = layout.Peers[n].Where(x => values[x] != 0).ToArray()
                };
            }
        }

        // 3. Singleton caché
        for (int u = 0; u < layout.Units.Length; u++)
        {
            var unit = layout.Units[u];
            for (int d = 1; d <= layout.Size; d++)
            {
                if (unit.Any(i => values[i] == d)) continue;
                int bit = 1 << d, place = -1, count = 0;
                foreach (var i in unit)
                {
                    if (values[i] == 0 && (SudokuSolver.Candidates(layout, values, i) & bit) != 0)
                    {
                        count++;
                        place = i;
                    }
                }
                if (count == 1 && solution[place] == d)
                {
                    return new HintResult
                    {
                        Kind = HintKind.HiddenSingle,
                        Index = place,
                        Digit = d,
                        Title = "Singleton caché",
                        Explanation = $"Dans {BoardLayout.UnitName(layout.UnitKinds[u])}, le {d} ne peut aller qu'à cet endroit.",
                        Highlight = unit
                    };
                }
            }
        }

        // 4. Révélation
        int target = -1;
        if (preferIndex is int sel && values[sel] == 0) target = sel;
        if (target < 0)
        {
            int bestCount = int.MaxValue;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] != 0) continue;
                int c = SudokuSolver.BitCount(SudokuSolver.Candidates(layout, values, i));
                if (c < bestCount) { bestCount = c; target = i; }
            }
        }
        if (target < 0) return null;

        return new HintResult
        {
            Kind = HintKind.Reveal,
            Index = target,
            Digit = solution[target],
            Title = "Case révélée",
            Explanation = "Aucune déduction simple ici : je te révèle cette case.",
            Highlight = new[] { target }
        };
    }
}
