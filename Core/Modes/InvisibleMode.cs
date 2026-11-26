using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Modes;

/// <summary>
/// Mémoire : la grille de départ est visible quelques secondes, puis ses chiffres disparaissent.
/// Tes propres chiffres restent visibles. Quelques « coups d'œil » de 3 s sont disponibles.
/// </summary>
public sealed class InvisibleMode : GameModeBase
{
    private const int PeekDuration = 3;

    public override GameModeId Id => GameModeId.Invisible;
    public override string Name => "Invisible";
    public override string Icon => "👻";
    public override string AccentHex => "#8E6CEF";
    public override string Tagline => "Mémorise, puis tout disparaît";
    public override string Description =>
        "Tu as quelques secondes pour mémoriser la grille, puis les chiffres de départ deviennent invisibles " +
        "(leurs cases restent marquées). Tes chiffres restent affichés. Le bouton « Coup d'œil » révèle la grille " +
        $"pendant {PeekDuration} s, un nombre limité de fois.";
    public override bool AllowAutoNotes => false;
    public override double ScoreMultiplier => 1.6;

    public static int MemorizeSeconds(Difficulty d) => ByDifficulty(d, 30, 25, 20, 15, 12);
    public static int Peeks(Difficulty d) => ByDifficulty(d, 5, 4, 3, 2, 1);

    public override IReadOnlyList<string> RuleChips(Difficulty difficulty)
    {
        var chips = base.RuleChips(difficulty).ToList();
        chips.Insert(1, $"🧠 {MemorizeSeconds(difficulty)} s pour mémoriser");
        chips.Insert(2, $"👀 {Peeks(difficulty)} coup(s) d'œil");
        return chips;
    }

    public override void OnStart(GameSession s)
    {
        s.ModeData.MemorizeRemaining = MemorizeSeconds(s.Difficulty);
        s.ModeData.PeeksLeft = Peeks(s.Difficulty);
        s.ModeData.PeekRemaining = 0;
    }

    public override void OnTick(GameSession s)
    {
        var d = s.ModeData;
        if (d.MemorizeRemaining > 0)
        {
            d.MemorizeRemaining--;
            if (d.MemorizeRemaining == 0) s.RaiseMessage("🙈 Les chiffres ont disparu ! À toi de jouer.", MessageKind.Info);
        }
        if (d.PeekRemaining > 0) d.PeekRemaining--;
    }

    public override bool IsInputLocked(GameSession s) => s.ModeData.MemorizeRemaining > 0;

    public override bool TryHandleHint(GameSession s)
    {
        var d = s.ModeData;
        if (d.MemorizeRemaining > 0)
        {
            d.MemorizeRemaining = 0;
            s.RaiseMessage("🙈 C'est parti ! Les chiffres ont disparu.", MessageKind.Info);
            return true;
        }
        if (d.PeekRemaining > 0) return true;
        if (d.PeeksLeft <= 0)
        {
            s.RaiseMessage("Plus aucun coup d'œil disponible.", MessageKind.Warning);
            return true;
        }
        d.PeeksLeft--;
        d.PeeksUsed++;
        d.PeekRemaining = PeekDuration;
        s.RaiseFeedback(FeedbackKind.Peek, -1);
        s.RaiseMessage($"👀 Coup d'œil : {PeekDuration} secondes !", MessageKind.Hint);
        return true;
    }

    public override string HintLabel(GameSession s) =>
        s.ModeData.MemorizeRemaining > 0 ? "Prêt !" : $"Coup d'œil ({s.ModeData.PeeksLeft})";

    public override string HintIcon(GameSession s) => s.ModeData.MemorizeRemaining > 0 ? "🚀" : "👀";

    public override CellVisibility GetVisibility(GameSession s, int index)
    {
        if (!s.IsGiven(index)) return CellVisibility.Visible;
        if (s.Status != GameStatus.Playing) return CellVisibility.Visible;
        return s.ModeData.MemorizeRemaining > 0 || s.ModeData.PeekRemaining > 0
            ? CellVisibility.Visible
            : CellVisibility.HiddenGiven;
    }

    public override string? StatusText(GameSession s)
    {
        if (s.ModeData.MemorizeRemaining > 0) return $"🧠 Mémorise la grille : {s.ModeData.MemorizeRemaining} s";
        if (s.ModeData.PeekRemaining > 0) return $"👀 Coup d'œil : {s.ModeData.PeekRemaining} s";
        return null;
    }

    public override int BonusOnWin(GameSession s) => s.ModeData.PeeksLeft * 150;
}
