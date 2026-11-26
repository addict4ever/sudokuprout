using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;

namespace SudokuPouet.Core.Modes;

/// <summary>
/// Des bombes apparaissent sur des cases vides avec une mèche.
/// Place le bon chiffre dans la case piégée pour la désamorcer.
/// Si la mèche arrive à zéro : BOOM, le bloc est soufflé (tes chiffres y sont effacés) et tu perds une vie.
/// </summary>
public sealed class ExplosiveMode : GameModeBase
{
    public override GameModeId Id => GameModeId.Explosif;
    public override string Name => "Explosif";
    public override string Icon => "💣";
    public override string AccentHex => "#E5484D";
    public override string Tagline => "Désamorce les bombes à temps";
    public override string Description =>
        "Des bombes apparaissent régulièrement sur des cases vides, avec une mèche qui se consume. " +
        "Trouve le bon chiffre de la case piégée pour la désamorcer (+100 points). Un mauvais chiffre raccourcit la mèche de 10 s. " +
        "Si elle explose, le bloc est soufflé (tes chiffres y sont effacés) et tu perds une vie.";
    public override bool? ForceShowErrors => true;
    public override double ScoreMultiplier => 1.5;

    public override int GetMaxLives(Difficulty d) => 3;
    private static int SpawnInterval(Difficulty d) => ByDifficulty(d, 45, 40, 35, 30, 25);
    private static int FuseLength(Difficulty d) => ByDifficulty(d, 60, 50, 45, 40, 35);
    private static int MaxBombs(Difficulty d) => ByDifficulty(d, 1, 1, 2, 2, 3);

    public override IReadOnlyList<string> RuleChips(Difficulty difficulty)
    {
        var chips = base.RuleChips(difficulty).ToList();
        chips.Insert(1, $"💣 mèche {FuseLength(difficulty)} s");
        return chips;
    }

    public override void OnStart(GameSession s)
    {
        s.ModeData.NextBombIn = 8;
        s.ModeData.Bombs.Clear();
    }

    public override void OnTick(GameSession s)
    {
        var data = s.ModeData;

        foreach (var bomb in data.Bombs.ToList())
        {
            bomb.Fuse--;
            if (bomb.Fuse <= 0) Explode(s, bomb);
            if (s.Status != GameStatus.Playing) return;
        }

        data.NextBombIn--;
        if (data.NextBombIn <= 0)
        {
            data.NextBombIn = SpawnInterval(s.Difficulty);
            if (data.Bombs.Count < MaxBombs(s.Difficulty)) Spawn(s);
        }
    }

    private void Spawn(GameSession s)
    {
        var candidates = Enumerable.Range(0, s.Layout.CellCount)
            .Where(i => !s.IsGiven(i) && s.Values[i] == 0 && s.ModeData.Bombs.All(b => b.Index != i))
            .ToList();
        if (candidates.Count == 0) return;

        int index = candidates[s.Random.Next(candidates.Count)];
        int fuse = FuseLength(s.Difficulty);
        s.ModeData.Bombs.Add(new BombState { Index = index, Fuse = fuse, FuseTotal = fuse });
        s.RaiseMessage($"💣 Une bombe est apparue ! Mèche : {fuse} s.", MessageKind.Warning);
    }

    private static void Explode(GameSession s, BombState bomb)
    {
        s.ModeData.Bombs.Remove(bomb);
        s.ModeData.BombsExploded++;
        int boxIndex = s.Layout.BoxOf(bomb.Index);
        var box = s.Layout.Units[2 * s.Layout.Size + boxIndex];
        int cleared = s.ClearPlayerCells(box);
        s.RaiseFeedback(FeedbackKind.Explosion, bomb.Index);
        s.LoseLife(cleared > 0 ? $"💥 BOOM ! {cleared} case(s) soufflée(s)." : "💥 BOOM !");
    }

    public override void OnCorrectEntry(GameSession s, int index)
    {
        var bomb = s.ModeData.Bombs.FirstOrDefault(b => b.Index == index);
        if (bomb == null) return;
        s.ModeData.Bombs.Remove(bomb);
        s.ModeData.BombsDefused++;
        s.BonusPoints += 100;
        s.RaiseFeedback(FeedbackKind.Defused, index);
        s.RaiseMessage("✂️ Bombe désamorcée ! +100", MessageKind.Success);
    }

    public override void OnWrongEntry(GameSession s, int index)
    {
        var bomb = s.ModeData.Bombs.FirstOrDefault(b => b.Index == index);
        if (bomb == null) return;
        bomb.Fuse = Math.Max(1, bomb.Fuse - 10);
        s.RaiseMessage("🔥 Mauvais fil ! La mèche raccourcit de 10 s.", MessageKind.Danger);
    }

    public override string? StatusText(GameSession s)
    {
        var next = s.ModeData.Bombs.OrderBy(b => b.Fuse).FirstOrDefault();
        return next == null ? null : $"💣 Bombe active · explosion dans {next.Fuse} s";
    }
}
