using SudokuPouet.Core.Engine;
using SudokuPouet.Core.Models;
using SudokuPouet.Core.Modes;

namespace SudokuPouet.Core.Game;

/// <summary>Ce que la page de jeu doit lancer : une nouvelle grille, une reprise ou une grille importée.</summary>
public sealed class GameLaunchRequest
{
    public GameModeId Mode { get; init; } = GameModeId.Classique;
    public Difficulty Difficulty { get; init; } = Difficulty.Moyen;
    public GameSnapshot? Resume { get; init; }
    public SudokuPuzzle? CustomPuzzle { get; init; }

    /// <summary>Demande équivalente pour « Rejouer ».</summary>
    public GameLaunchRequest Replay(GameSession finished) => new()
    {
        Mode = finished.Mode.Id,
        Difficulty = finished.Difficulty,
        CustomPuzzle = finished.IsCustom ? new SudokuPuzzle(finished.Layout, finished.Givens, finished.Solution) : null
    };
}

/// <summary>Fabrique de sessions (appelée hors du thread UI : la génération peut prendre une fraction de seconde).</summary>
public static class GameFactory
{
    public static GameSession Create(GameLaunchRequest request, CancellationToken ct = default)
    {
        if (request.Resume != null)
            return GameSession.FromSnapshot(request.Resume, GameModeCatalog.Find(request.Resume.ModeId));

        var mode = GameModeCatalog.Get(request.Mode);
        var difficulty = mode.ResolveDifficulty(request.Difficulty);

        if (request.CustomPuzzle != null)
            return GameSession.CreateNew(mode, difficulty, request.CustomPuzzle, isCustom: true);

        var layout = mode.GetLayout(difficulty);
        int? seed = mode.GetSeed();
        var rng = seed.HasValue ? new Random(seed.Value) : new Random();
        var puzzle = SudokuGenerator.Generate(layout, difficulty, rng, ct);
        var daily = mode.IsDaily ? DailyChallenge.Today() : null;
        return GameSession.CreateNew(mode, difficulty, puzzle, mode.IsDaily, daily?.Key ?? "");
    }
}
