namespace SudokuPouet.Core.Modes;

/// <summary>Registre central des modes. Ajouter un mode = ajouter une ligne ici.</summary>
public static class GameModeCatalog
{
    private static readonly IReadOnlyList<IGameMode> _all = new IGameMode[]
    {
        new ClassicMode(),
        new DailyMode(),
        new ChronoMode(),
        new SurvivalMode(),
        new ExplosiveMode(),
        new InvisibleMode(),
        new EnigmaMode(),
        new FogMode(),
        new DiagonalMode(),
        new MiniMode(),
        new ZenMode(),
        new KidsMode(),
    };

    public static IReadOnlyList<IGameMode> All => _all;

    public static IGameMode Get(GameModeId id) => _all.First(m => m.Id == id);

    /// <summary>Retrouve un mode par son identifiant ou son ancien nom (« Énigme », « Enfants »…). Classique par défaut.</summary>
    public static IGameMode Find(string? idOrName)
    {
        if (string.IsNullOrWhiteSpace(idOrName)) return Get(GameModeId.Classique);
        if (Enum.TryParse(idOrName, true, out GameModeId id)) return Get(id);
        var byName = _all.FirstOrDefault(m => string.Equals(m.Name, idOrName, StringComparison.OrdinalIgnoreCase));
        return byName ?? Get(GameModeId.Classique);
    }
}
