namespace SudokuPouet.Core.Modes;

/// <summary>Détente : ni chrono affiché, ni score, ni pénalité.</summary>
public sealed class ZenMode : GameModeBase
{
    public override GameModeId Id => GameModeId.Zen;
    public override string Name => "Zen";
    public override string Icon => "🍃";
    public override string AccentHex => "#4CAF7A";
    public override string Tagline => "Sans chrono, sans pression";
    public override string Description =>
        "Aucun chronomètre affiché, aucun score, aucune pénalité. Les indices sont gratuits. " +
        "Idéal pour se détendre ou s'entraîner tranquillement.";
    public override bool ShowTimer => false;
    public override bool HasScore => false;
    public override bool CountErrors => false;
    public override bool HintsArePenalized => false;
    public override double ScoreMultiplier => 0;
}
