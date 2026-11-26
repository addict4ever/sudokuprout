using System.Text.Json;
using System.Text.Json.Serialization;

namespace SudokuPouet.Core.Game;

/// <summary>
/// Photo complète d'une partie : permet une reprise EXACTE
/// (cases données, solution, notes, temps, vies, état du mode…).
/// </summary>
public sealed class GameSnapshot
{
    public const int CurrentVersion = 2;

    public int Version { get; set; } = CurrentVersion;
    public string ModeId { get; set; } = "";
    public string Difficulty { get; set; } = "";
    public int Size { get; set; } = 9;
    public int BoxRows { get; set; } = 3;
    public int BoxCols { get; set; } = 3;
    public bool Diagonal { get; set; }

    public int[] Givens { get; set; } = Array.Empty<int>();
    public int[] Solution { get; set; } = Array.Empty<int>();
    public int[] Values { get; set; } = Array.Empty<int>();
    public int[] Notes { get; set; } = Array.Empty<int>();

    public int ElapsedSeconds { get; set; }
    public int Errors { get; set; }
    public int HintsUsed { get; set; }
    public int Inputs { get; set; }
    public int Lives { get; set; }
    public int MaxLives { get; set; }
    public int LivesLost { get; set; }
    public int CountdownRemaining { get; set; } = -1;
    public int BonusPoints { get; set; }

    public bool IsDaily { get; set; }
    public string DailyKey { get; set; } = "";
    public bool IsCustom { get; set; }

    public ModeData ModeData { get; set; } = new();
    public DateTime SavedAt { get; set; }

    /// <summary>Contrôle d'intégrité : évite de charger une sauvegarde corrompue.</summary>
    public bool IsValid(out string reason)
    {
        int n = Size * Size;
        if (Size is not (4 or 6 or 9)) { reason = "taille de grille inconnue"; return false; }
        if (BoxRows * BoxCols != Size) { reason = "blocs incohérents"; return false; }
        if (Givens.Length != n || Solution.Length != n || Values.Length != n || Notes.Length != n)
        { reason = "données de grille incomplètes"; return false; }
        if (Solution.Any(v => v < 1 || v > Size)) { reason = "solution invalide"; return false; }
        for (int i = 0; i < n; i++)
        {
            if (Givens[i] != 0 && Givens[i] != Solution[i]) { reason = "indices incohérents"; return false; }
            if (Values[i] < 0 || Values[i] > Size) { reason = "valeurs hors limites"; return false; }
        }
        if (string.IsNullOrWhiteSpace(ModeId)) { reason = "mode manquant"; return false; }
        reason = "";
        return true;
    }

    public string ToJson() => JsonSerializer.Serialize(this, SnapshotJsonContext.Default.GameSnapshot);

    public static GameSnapshot? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        return JsonSerializer.Deserialize(json, SnapshotJsonContext.Default.GameSnapshot);
    }
}

/// <summary>Sérialisation générée à la compilation (compatible avec le « trimming » Android).</summary>
[JsonSerializable(typeof(GameSnapshot))]
internal partial class SnapshotJsonContext : JsonSerializerContext
{
}
