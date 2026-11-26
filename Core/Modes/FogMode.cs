using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Modes;

/// <summary>Brouillard : tu ne vois les chiffres de départ qu'autour de la case sélectionnée.</summary>
public sealed class FogMode : GameModeBase
{
    public override GameModeId Id => GameModeId.Brouillard;
    public override string Name => "Brouillard";
    public override string Icon => "🌫️";
    public override string AccentHex => "#7A8CA5";
    public override string Tagline => "Tu ne vois qu'autour de toi";
    public override string Description =>
        "Un brouillard recouvre la grille : seules les cases proches de ta sélection sont visibles. " +
        "Tes propres chiffres et tes notes restent toujours affichés. Déplace-toi pour explorer et garde tout en mémoire !";
    public override bool AllowAutoNotes => false;
    public override bool AllowConflictHighlight => false;
    public override double ScoreMultiplier => 1.5;

    public static int Radius(Difficulty d) => ByDifficulty(d, 3, 2, 2, 1, 1);

    public override IReadOnlyList<string> RuleChips(Difficulty difficulty)
    {
        var chips = base.RuleChips(difficulty).ToList();
        int side = Radius(difficulty) * 2 + 1;
        chips.Insert(1, $"🔦 vision {side}×{side}");
        return chips;
    }

    public override CellVisibility GetVisibility(GameSession s, int index)
    {
        if (s.Status != GameStatus.Playing) return CellVisibility.Visible;
        if (!s.IsGiven(index) && s.Values[index] != 0) return CellVisibility.Visible;
        if (s.Selected is not int sel) return CellVisibility.Fogged;
        int dr = Math.Abs(s.Layout.Row(index) - s.Layout.Row(sel));
        int dc = Math.Abs(s.Layout.Col(index) - s.Layout.Col(sel));
        return Math.Max(dr, dc) <= Radius(s.Difficulty) ? CellVisibility.Visible : CellVisibility.Fogged;
    }

    public override string? StatusText(GameSession s) =>
        s.Selected == null ? "🌫️ Touche une case pour dissiper le brouillard" : null;
}
