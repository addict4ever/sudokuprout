using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Modes;

/// <summary>Comportement par défaut (= sudoku classique). Les modes ne surchargent que ce qui change.</summary>
public abstract class GameModeBase : IGameMode
{
    public abstract GameModeId Id { get; }
    public abstract string Name { get; }
    public abstract string Icon { get; }
    public abstract string Tagline { get; }
    public abstract string Description { get; }
    public virtual string AccentHex => "#2F6FED";

    public virtual bool UsesDifficulty => true;
    public virtual bool IsKids => false;
    public virtual bool IsDaily => false;

    public virtual bool ShowTimer => true;
    public virtual bool HasScore => true;
    public virtual bool CountErrors => true;
    public virtual bool? ForceShowErrors => null;
    public virtual bool AllowHints => true;
    public virtual bool HintsArePenalized => true;
    public virtual bool AllowAutoNotes => true;
    public virtual bool AllowReveal => true;
    public virtual bool AllowConflictHighlight => true;
    public virtual bool AutoWinOnComplete => true;
    public virtual double ScoreMultiplier => 1.0;

    public virtual BoardLayout GetLayout(Difficulty difficulty) => BoardLayout.Classic9;
    public virtual Difficulty ResolveDifficulty(Difficulty requested) => requested;
    public virtual int? GetSeed() => null;
    public virtual int GetMaxLives(Difficulty difficulty) => 0;

    public virtual IReadOnlyList<string> RuleChips(Difficulty difficulty)
    {
        var layout = GetLayout(ResolveDifficulty(difficulty));
        var chips = new List<string> { $"▦ {layout.Size}×{layout.Size}" };
        int lives = GetMaxLives(ResolveDifficulty(difficulty));
        if (lives > 0) chips.Add($"❤ {lives} vie{(lives > 1 ? "s" : "")}");
        if (!ShowTimer) chips.Add("∞ Sans chrono");
        if (!AllowHints) chips.Add("🚫 Sans indice");
        else if (!HintsArePenalized) chips.Add("💡 Indices gratuits");
        if (ScoreMultiplier > 1.0) chips.Add($"× {ScoreMultiplier:0.0} points");
        return chips;
    }

    public virtual void OnStart(GameSession session) { }
    public virtual void OnTick(GameSession session) { }
    public virtual void OnCorrectEntry(GameSession session, int index) { }
    public virtual void OnWrongEntry(GameSession session, int index) { }
    public virtual bool IsInputLocked(GameSession session) => false;
    public virtual bool TryHandleHint(GameSession session) => false;
    public virtual string HintLabel(GameSession session) => "Indice";
    public virtual string HintIcon(GameSession session) => "💡";
    public virtual CellVisibility GetVisibility(GameSession session, int index) => CellVisibility.Visible;
    public virtual string? StatusText(GameSession session) => null;
    public virtual CheckOutcome Check(GameSession session) => session.DefaultCheck();
    public virtual int BonusOnWin(GameSession session) => 0;

    protected static int ByDifficulty(Difficulty d, params int[] values) => values[Math.Clamp((int)d, 0, values.Length - 1)];
}
