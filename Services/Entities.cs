using SQLite;

namespace SudokuPouet.Services;

/// <summary>Partie en cours (une seule ligne, Id = 1). Le détail est un instantané JSON.</summary>
[Table("SavedGame")]
public sealed class SavedGameEntity
{
    [PrimaryKey] public int Id { get; set; } = 1;
    public string Json { get; set; } = "";
    public string ModeId { get; set; } = "";
    public string Difficulty { get; set; } = "";
    public int Progress { get; set; }
    public int ElapsedSeconds { get; set; }
    public int BoardSize { get; set; }
    public DateTime SavedAt { get; set; }
}

/// <summary>Une partie terminée (gagnée, perdue ou abandonnée).</summary>
[Table("GameRecord")]
public sealed class GameRecordEntity
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    [Indexed] public string ModeId { get; set; } = "";
    public string Difficulty { get; set; } = "";
    public int BoardSize { get; set; } = 9;
    public string Status { get; set; } = "";
    public bool Won { get; set; }
    public int TimeSeconds { get; set; }
    public int Errors { get; set; }
    public int Hints { get; set; }
    public int Score { get; set; }
    public int Stars { get; set; }
    [Indexed] public string DailyKey { get; set; } = "";
    [Indexed] public DateTime PlayedAt { get; set; }
}

[Table("Achievement")]
public sealed class AchievementEntity
{
    [PrimaryKey] public string Key { get; set; } = "";
    public DateTime UnlockedAt { get; set; }
}

/// <summary>Ancienne table de statistiques (version 1), lue une seule fois pour migration.</summary>
[Table("StatItem")]
public sealed class LegacyStatItem
{
    public int Id { get; set; }
    public string Mode { get; set; } = "";
    public string Difficulty { get; set; } = "";
    public int TimeInSeconds { get; set; }
    public int Errors { get; set; }
    public int Inputs { get; set; }
    public int FinalScore { get; set; }
    public int FinalProgress { get; set; }
    public string Stars { get; set; } = "";
    public DateTime PlayedAt { get; set; }
}
