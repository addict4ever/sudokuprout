using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Modes;

public enum GameModeId
{
    Classique, Chrono, Explosif, Invisible, Enigme, Enfants,
    Zen, Survie, Quotidien, SudokuX, Brouillard, Mini
}

public enum CellVisibility { Visible, HiddenGiven, Fogged }

/// <summary>
/// Contrat d'un mode de jeu. Pour ajouter un mode :
///   1. créer une classe qui hérite de <see cref="GameModeBase"/> ;
///   2. surcharger seulement les règles qui changent ;
///   3. l'ajouter dans <see cref="GameModeCatalog"/>.
/// Aucune page ni aucun service n'a besoin d'être modifié.
/// </summary>
public interface IGameMode
{
    GameModeId Id { get; }
    string Name { get; }
    string Icon { get; }
    string Tagline { get; }
    string Description { get; }
    string AccentHex { get; }

    bool UsesDifficulty { get; }
    bool IsKids { get; }
    bool IsDaily { get; }

    // --- Règles ---
    bool ShowTimer { get; }
    bool HasScore { get; }
    bool CountErrors { get; }
    bool? ForceShowErrors { get; }
    bool AllowHints { get; }
    bool HintsArePenalized { get; }
    bool AllowAutoNotes { get; }
    bool AllowReveal { get; }
    bool AllowConflictHighlight { get; }
    bool AutoWinOnComplete { get; }
    double ScoreMultiplier { get; }

    BoardLayout GetLayout(Difficulty difficulty);
    Difficulty ResolveDifficulty(Difficulty requested);
    int? GetSeed();
    int GetMaxLives(Difficulty difficulty);
    IReadOnlyList<string> RuleChips(Difficulty difficulty);

    // --- Crochets (hooks) appelés par la session ---
    void OnStart(GameSession session);
    void OnTick(GameSession session);
    void OnCorrectEntry(GameSession session, int index);
    void OnWrongEntry(GameSession session, int index);
    bool IsInputLocked(GameSession session);
    bool TryHandleHint(GameSession session);
    string HintLabel(GameSession session);
    string HintIcon(GameSession session);
    CellVisibility GetVisibility(GameSession session, int index);
    string? StatusText(GameSession session);
    CheckOutcome Check(GameSession session);
    int BonusOnWin(GameSession session);
}
