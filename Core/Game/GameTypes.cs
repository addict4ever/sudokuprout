using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Game;

public enum GameStatus { Playing, Won, Lost, Revealed }

public enum MessageKind { Info, Success, Warning, Danger, Hint }

public sealed record GameMessage(string Text, MessageKind Kind);

public enum FeedbackKind { Correct, Wrong, Note, Erase, Hint, Explosion, Defused, Win, Lose, Peek }

public sealed record GameFeedback(FeedbackKind Kind, int Index);

/// <summary>Une modification d'une case (pour Annuler / Rétablir).</summary>
public readonly record struct CellChange(int Index, int OldValue, int OldNotes, int NewValue, int NewNotes);

public sealed class Move
{
    public List<CellChange> Changes { get; } = new();
}

/// <summary>Bombe du mode Explosif.</summary>
public sealed class BombState
{
    public int Index { get; set; }
    public int Fuse { get; set; }
    public int FuseTotal { get; set; }
}

/// <summary>
/// État propre aux modes, sérialisable. Un nouveau mode peut y ajouter ses champs
/// sans toucher au reste de la session.
/// </summary>
public sealed class ModeData
{
    public List<BombState> Bombs { get; set; } = new();
    public int NextBombIn { get; set; }
    public int BombsDefused { get; set; }
    public int BombsExploded { get; set; }

    public int MemorizeRemaining { get; set; }
    public int PeeksLeft { get; set; }
    public int PeeksUsed { get; set; }
    public int PeekRemaining { get; set; }

    public int ValidationsLeft { get; set; }
    public int ValidationsUsed { get; set; }

    public int CorrectStreak { get; set; }
    public bool LowTimeWarned { get; set; }

    /// <summary>Copie profonde (la sauvegarde est écrite en arrière-plan pendant que le jeu continue).</summary>
    public ModeData Clone()
    {
        var copy = (ModeData)MemberwiseClone();
        copy.Bombs = Bombs.Select(b => new BombState { Index = b.Index, Fuse = b.Fuse, FuseTotal = b.FuseTotal }).ToList();
        return copy;
    }
}

/// <summary>Résultat de la vérification d'une grille.</summary>
public sealed class CheckOutcome
{
    public int[] WrongCells { get; init; } = Array.Empty<int>();
    public bool RevealPositions { get; init; } = true;
    public string Message { get; init; } = "";
}

/// <summary>Résumé d'une partie terminée (statistiques + succès).</summary>
public sealed class GameResult
{
    public string ModeId { get; init; } = "";
    public Difficulty Difficulty { get; init; }
    public int BoardSize { get; init; }
    public GameStatus Status { get; init; }
    public int TimeSeconds { get; init; }
    public int Errors { get; init; }
    public int Hints { get; init; }
    public int Score { get; init; }
    public int Stars { get; init; }
    public int LivesLost { get; init; }
    public int PeeksUsed { get; init; }
    public int ValidationsUsed { get; init; }
    public int BombsDefused { get; init; }
    public bool IsDaily { get; init; }
    public string DailyKey { get; init; } = "";
    public string? LossReason { get; init; }
    public bool Won => Status == GameStatus.Won;
}
