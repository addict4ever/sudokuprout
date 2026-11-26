using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Modes;

/// <summary>
/// Logique pure : aucune aide pendant la partie (pas d'indice, pas d'erreur affichée, pas de notes auto,
/// pas de surlignage des conflits). Tu valides toi-même, avec un nombre limité de validations.
/// </summary>
public sealed class EnigmaMode : GameModeBase
{
    public override GameModeId Id => GameModeId.Enigme;
    public override string Name => "Énigme";
    public override string Icon => "🔍";
    public override string AccentHex => "#2B9A8F";
    public override string Tagline => "Logique pure, aucune aide";
    public override string Description =>
        "Comme un vrai casse-tête : aucune erreur n'est signalée, aucun indice, pas de notes automatiques ni de surlignage des conflits. " +
        "Quand tu penses avoir fini, appuie sur « Valider ». Tu n'as droit qu'à quelques validations : si la grille est fausse, " +
        "tu sais seulement combien de cases sont incorrectes, pas lesquelles.";
    public override bool? ForceShowErrors => false;
    public override bool CountErrors => false;
    public override bool AllowAutoNotes => false;
    public override bool AllowConflictHighlight => false;
    public override bool AutoWinOnComplete => false;
    public override double ScoreMultiplier => 1.4;

    public static int Validations(Difficulty d) => ByDifficulty(d, 3, 3, 3, 2, 1);

    public override IReadOnlyList<string> RuleChips(Difficulty difficulty)
    {
        var chips = base.RuleChips(difficulty).ToList();
        chips.Insert(1, "🚫 Sans aide");
        chips.Insert(2, $"✔ {Validations(difficulty)} validation(s)");
        return chips;
    }

    public override void OnStart(GameSession s) => s.ModeData.ValidationsLeft = Validations(s.Difficulty);

    public override bool TryHandleHint(GameSession s)
    {
        s.CheckGrid();
        return true;
    }

    public override string HintLabel(GameSession s) => $"Valider ({s.ModeData.ValidationsLeft})";
    public override string HintIcon(GameSession s) => "✔️";

    public override CheckOutcome Check(GameSession s)
    {
        int empty = s.EmptyCount;
        if (empty > 0)
            return new CheckOutcome { RevealPositions = false, Message = $"Termine la grille avant de valider ({empty} case(s) vide(s))." };

        s.ModeData.ValidationsUsed++;
        s.ModeData.ValidationsLeft = Math.Max(0, s.ModeData.ValidationsLeft - 1);
        int wrong = Enumerable.Range(0, s.Layout.CellCount).Count(s.IsWrong);

        if (wrong == 0)
        {
            s.Win();
            return new CheckOutcome { Message = "🔓 Énigme résolue !" };
        }
        if (s.ModeData.ValidationsLeft == 0)
        {
            s.Lose($"🔒 Raté : {wrong} case(s) incorrecte(s) et plus aucune validation.");
            return new CheckOutcome { RevealPositions = false, WrongCells = new int[wrong] };
        }
        return new CheckOutcome
        {
            RevealPositions = false,
            WrongCells = new int[wrong],
            Message = $"❌ {wrong} case(s) incorrecte(s). Il te reste {s.ModeData.ValidationsLeft} validation(s)."
        };
    }

    public override int BonusOnWin(GameSession s) => s.ModeData.ValidationsLeft * 150;
}
