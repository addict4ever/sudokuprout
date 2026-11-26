namespace SudokuPouet.Core.Models;

/// <summary>Niveaux de difficulté. L'ordre compte (comparaisons &lt; / &gt;).</summary>
public enum Difficulty
{
    Debutant = 0,
    Facile = 1,
    Moyen = 2,
    Difficile = 3,
    Expert = 4
}

public static class DifficultyExtensions
{
    public static readonly Difficulty[] All =
    {
        Difficulty.Debutant, Difficulty.Facile, Difficulty.Moyen, Difficulty.Difficile, Difficulty.Expert
    };

    public static string DisplayName(this Difficulty d) => d switch
    {
        Difficulty.Debutant => "Débutant",
        Difficulty.Facile => "Facile",
        Difficulty.Moyen => "Moyen",
        Difficulty.Difficile => "Difficile",
        Difficulty.Expert => "Expert",
        _ => d.ToString()
    };

    public static string Pips(this Difficulty d) => new string('●', (int)d + 1) + new string('○', 4 - (int)d);

    /// <summary>
    /// Convertit un texte (y compris les anciennes valeurs « Easy », « Médium »…) en difficulté.
    /// Ne lève jamais d'exception : retourne Moyen par défaut.
    /// </summary>
    public static Difficulty Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return Difficulty.Moyen;
        if (Enum.TryParse(value, true, out Difficulty parsed)) return parsed;

        return value.Trim().ToLowerInvariant() switch
        {
            "easy" or "débutant" or "debutant" => Difficulty.Debutant,
            "facile" => Difficulty.Facile,
            "médium" or "medium" or "moyen" => Difficulty.Moyen,
            "difficile" or "hard" => Difficulty.Difficile,
            "expert" => Difficulty.Expert,
            _ => Difficulty.Moyen
        };
    }
}
