using System.Text;
using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Engine;

public sealed class ParseResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = "";
    public SudokuPuzzle? Puzzle { get; init; }
    public Difficulty EstimatedDifficulty { get; init; }

    public static ParseResult Fail(string message) => new() { Success = false, Message = message };
}

/// <summary>
/// Import / export de grilles au format texte.
/// Accepte 16, 36 ou 81 caractères : chiffres, et « 0 », « . », « _ », « x » pour les cases vides.
/// Les espaces, retours à la ligne et séparateurs (| - +) sont ignorés.
/// </summary>
public static class PuzzleParser
{
    public static ParseResult Parse(string? text, bool diagonal = false)
    {
        if (string.IsNullOrWhiteSpace(text))
            return ParseResult.Fail("Le texte est vide.");

        var cells = new List<int>();
        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch) || ch is '|' or '-' or '+' or ',' or ';') continue;
            if (ch is '.' or '0' or '_' or 'x' or 'X' or '*') { cells.Add(0); continue; }
            if (ch >= '1' && ch <= '9') { cells.Add(ch - '0'); continue; }
            return ParseResult.Fail($"Caractère invalide : « {ch} ». Utilise des chiffres et « . » ou « 0 » pour les cases vides.");
        }

        int size = cells.Count switch { 16 => 4, 36 => 6, 81 => 9, _ => 0 };
        if (size == 0)
            return ParseResult.Fail($"{cells.Count} case(s) trouvée(s). Il en faut exactement 81 (9×9), 36 (6×6) ou 16 (4×4).");

        if (cells.Any(v => v > size))
            return ParseResult.Fail($"Une grille {size}×{size} n'accepte que les chiffres 1 à {size}.");

        var layout = BoardLayout.ForSize(size, diagonal && size == 9);
        var givens = cells.ToArray();
        int clues = givens.Count(v => v != 0);

        if (!SudokuSolver.IsConsistent(layout, givens))
            return ParseResult.Fail("La grille contient un doublon dans une ligne, une colonne ou un bloc.");

        if (clues < (size == 9 ? 17 : size == 6 ? 8 : 4))
            return ParseResult.Fail($"Seulement {clues} chiffre(s) donné(s) : c'est trop peu pour une solution unique.");

        int solutions = SudokuSolver.CountSolutions(layout, givens, 2);
        if (solutions == 0)
            return ParseResult.Fail("Cette grille n'a aucune solution.");
        if (solutions > 1)
            return ParseResult.Fail("Cette grille a plusieurs solutions : un vrai sudoku n'en a qu'une.");

        var solution = SudokuSolver.Solve(layout, givens)!;
        return new ParseResult
        {
            Success = true,
            Puzzle = new SudokuPuzzle(layout, givens, solution),
            EstimatedDifficulty = SudokuGenerator.Estimate(layout, givens),
            Message = $"Grille {size}×{size} valide · {clues} indices · solution unique ✔"
        };
    }

    /// <summary>Exporte en lignes lisibles (« . » pour les cases vides).</summary>
    public static string ToText(BoardLayout layout, int[] values)
    {
        var sb = new StringBuilder();
        for (int r = 0; r < layout.Size; r++)
        {
            for (int c = 0; c < layout.Size; c++)
            {
                int v = values[layout.Index(r, c)];
                sb.Append(v == 0 ? '.' : (char)('0' + v));
            }
            if (r < layout.Size - 1) sb.Append('\n');
        }
        return sb.ToString();
    }

    public static string ToCompact(int[] values) => string.Concat(values.Select(v => v == 0 ? "." : v.ToString()));
}
