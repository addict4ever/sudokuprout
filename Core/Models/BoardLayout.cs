using System.Collections.Concurrent;

namespace SudokuPouet.Core.Models;

public enum UnitKind { Row, Column, Box, Diagonal }

/// <summary>
/// Décrit la géométrie d'une grille (4×4, 6×6, 9×9, avec ou sans diagonales)
/// et pré-calcule les unités (lignes, colonnes, blocs, diagonales) et les « pairs » de chaque case.
/// Toute la logique du moteur est générique grâce à cette classe.
/// </summary>
public sealed class BoardLayout
{
    private static readonly ConcurrentDictionary<string, BoardLayout> Cache = new();

    public int Size { get; }
    public int BoxRows { get; }
    public int BoxCols { get; }
    public bool Diagonal { get; }
    public int CellCount => Size * Size;

    /// <summary>Masque de bits des chiffres possibles (bits 1..Size).</summary>
    public int AllMask { get; }

    public int[][] Units { get; }
    public UnitKind[] UnitKinds { get; }
    public int[][] UnitsOfCell { get; }
    public int[][] Peers { get; }

    public string Key => $"{Size}:{BoxRows}x{BoxCols}:{(Diagonal ? "X" : "-")}";

    public static BoardLayout Classic9 => Get(9, 3, 3, false);
    public static BoardLayout Diagonal9 => Get(9, 3, 3, true);
    public static BoardLayout Six => Get(6, 2, 3, false);
    public static BoardLayout Four => Get(4, 2, 2, false);

    public static BoardLayout ForSize(int size, bool diagonal = false) => size switch
    {
        4 => Four,
        6 => Six,
        9 => diagonal ? Diagonal9 : Classic9,
        _ => throw new ArgumentOutOfRangeException(nameof(size), $"Taille de grille non supportée : {size}")
    };

    public static BoardLayout Get(int size, int boxRows, int boxCols, bool diagonal)
    {
        if (boxRows * boxCols != size)
            throw new ArgumentException($"Blocs {boxRows}×{boxCols} incompatibles avec une grille {size}×{size}.");
        var key = $"{size}:{boxRows}x{boxCols}:{(diagonal ? "X" : "-")}";
        return Cache.GetOrAdd(key, _ => new BoardLayout(size, boxRows, boxCols, diagonal));
    }

    private BoardLayout(int size, int boxRows, int boxCols, bool diagonal)
    {
        Size = size;
        BoxRows = boxRows;
        BoxCols = boxCols;
        Diagonal = diagonal;
        AllMask = ((1 << (size + 1)) - 1) & ~1;

        var units = new List<int[]>();
        var kinds = new List<UnitKind>();

        for (int r = 0; r < size; r++)
        {
            units.Add(Enumerable.Range(0, size).Select(c => Index(r, c)).ToArray());
            kinds.Add(UnitKind.Row);
        }
        for (int c = 0; c < size; c++)
        {
            units.Add(Enumerable.Range(0, size).Select(r => Index(r, c)).ToArray());
            kinds.Add(UnitKind.Column);
        }
        for (int br = 0; br < size; br += boxRows)
        {
            for (int bc = 0; bc < size; bc += boxCols)
            {
                var box = new List<int>();
                for (int r = br; r < br + boxRows; r++)
                    for (int c = bc; c < bc + boxCols; c++)
                        box.Add(Index(r, c));
                units.Add(box.ToArray());
                kinds.Add(UnitKind.Box);
            }
        }
        if (diagonal)
        {
            units.Add(Enumerable.Range(0, size).Select(i => Index(i, i)).ToArray());
            kinds.Add(UnitKind.Diagonal);
            units.Add(Enumerable.Range(0, size).Select(i => Index(i, size - 1 - i)).ToArray());
            kinds.Add(UnitKind.Diagonal);
        }

        Units = units.ToArray();
        UnitKinds = kinds.ToArray();

        UnitsOfCell = new int[CellCount][];
        Peers = new int[CellCount][];
        for (int i = 0; i < CellCount; i++)
        {
            var ofCell = new List<int>();
            var peers = new HashSet<int>();
            for (int u = 0; u < Units.Length; u++)
            {
                if (Array.IndexOf(Units[u], i) < 0) continue;
                ofCell.Add(u);
                foreach (var p in Units[u])
                    if (p != i) peers.Add(p);
            }
            UnitsOfCell[i] = ofCell.ToArray();
            Peers[i] = peers.OrderBy(p => p).ToArray();
        }
    }

    public int Index(int row, int col) => row * Size + col;
    public int Row(int index) => index / Size;
    public int Col(int index) => index % Size;

    public int BoxOf(int index)
    {
        int r = Row(index), c = Col(index);
        return (r / BoxRows) * (Size / BoxCols) + (c / BoxCols);
    }

    public bool IsOnDiagonal(int index)
    {
        if (!Diagonal) return false;
        int r = Row(index), c = Col(index);
        return r == c || r + c == Size - 1;
    }

    public bool ArePeers(int a, int b) => a != b && Array.BinarySearch(Peers[a], b) >= 0;

    public static string UnitName(UnitKind kind) => kind switch
    {
        UnitKind.Row => "cette ligne",
        UnitKind.Column => "cette colonne",
        UnitKind.Box => "ce bloc",
        UnitKind.Diagonal => "cette diagonale",
        _ => "cette zone"
    };
}
