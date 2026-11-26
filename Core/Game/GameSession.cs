using SudokuPouet.Core.Engine;
using SudokuPouet.Core.Models;
using SudokuPouet.Core.Modes;

namespace SudokuPouet.Core.Game;

/// <summary>Options venant des réglages du joueur.</summary>
public sealed class SessionOptions
{
    public bool ShowErrors { get; set; } = true;
    public bool AutoRemoveNotes { get; set; } = true;
    public bool AutoAdvance { get; set; }
}

/// <summary>
/// Cœur d'une partie : état de la grille, coups, annuler/rétablir, notes, indices, vies, fin de partie.
/// Aucune dépendance à l'interface : la page écoute les événements et redessine.
/// </summary>
public sealed class GameSession
{
    private readonly Stack<Move> _undo = new();
    private readonly Stack<Move> _redo = new();
    private readonly bool[] _isGiven;
    private bool _fullButWrongWarned;

    public IGameMode Mode { get; }
    public Difficulty Difficulty { get; }
    public BoardLayout Layout { get; }
    public int[] Givens { get; }
    public int[] Solution { get; }
    public int[] Values { get; private set; }
    public int[] Notes { get; private set; }

    public SessionOptions Options { get; set; } = new();
    public Random Random { get; } = new();
    public ModeData ModeData { get; private set; } = new();

    public GameStatus Status { get; private set; } = GameStatus.Playing;
    public bool IsPaused { get; private set; }
    public string? LossReason { get; private set; }

    public int ElapsedSeconds { get; private set; }
    public int Errors { get; private set; }
    public int HintsUsed { get; private set; }
    public int Inputs { get; private set; }
    public int Lives { get; private set; }
    public int MaxLives { get; private set; }
    public int LivesLost { get; private set; }
    public int CountdownRemaining { get; set; } = -1;
    public int BonusPoints { get; set; }

    public bool IsDaily { get; private init; }
    public string DailyKey { get; private init; } = "";
    public bool IsCustom { get; private init; }

    public int? Selected { get; private set; }
    public bool NotesMode { get; set; }
    public HintResult? ActiveHint { get; private set; }
    public int[] FlashCells { get; private set; } = Array.Empty<int>();
    public int LastPlacedIndex { get; private set; } = -1;
    public GameMessage? LastMessage { get; private set; }

    public bool CanUndo => _undo.Count > 0 && Status == GameStatus.Playing;
    public bool CanRedo => _redo.Count > 0 && Status == GameStatus.Playing;
    public bool IsPlaying => Status == GameStatus.Playing && !IsPaused;
    public bool EffectiveShowErrors => Mode.ForceShowErrors ?? Options.ShowErrors;

    public event Action? Changed;
    public event Action<GameMessage>? MessageRaised;
    public event Action<GameFeedback>? Feedback;
    public event Action<GameStatus>? Ended;

    private GameSession(IGameMode mode, Difficulty difficulty, BoardLayout layout, int[] givens, int[] solution)
    {
        Mode = mode;
        Difficulty = difficulty;
        Layout = layout;
        Givens = (int[])givens.Clone();
        Solution = (int[])solution.Clone();
        Values = (int[])givens.Clone();
        Notes = new int[layout.CellCount];
        _isGiven = givens.Select(v => v != 0).ToArray();
    }

    // ------------------------------------------------------------------ création

    public static GameSession CreateNew(IGameMode mode, Difficulty difficulty, SudokuPuzzle puzzle,
                                        bool isDaily = false, string dailyKey = "", bool isCustom = false)
    {
        var s = new GameSession(mode, difficulty, puzzle.Layout, puzzle.Givens, puzzle.Solution)
        {
            IsDaily = isDaily,
            DailyKey = dailyKey,
            IsCustom = isCustom
        };
        s.MaxLives = mode.GetMaxLives(difficulty);
        s.Lives = s.MaxLives;
        mode.OnStart(s);
        return s;
    }

    public static GameSession FromSnapshot(GameSnapshot snap, IGameMode mode)
    {
        if (!snap.IsValid(out var reason))
            throw new InvalidDataException($"Sauvegarde invalide : {reason}.");

        var layout = BoardLayout.Get(snap.Size, snap.BoxRows, snap.BoxCols, snap.Diagonal);
        var s = new GameSession(mode, DifficultyExtensions.Parse(snap.Difficulty), layout, snap.Givens, snap.Solution)
        {
            IsDaily = snap.IsDaily,
            DailyKey = snap.DailyKey ?? "",
            IsCustom = snap.IsCustom
        };
        for (int i = 0; i < layout.CellCount; i++)
        {
            s.Values[i] = s._isGiven[i] ? s.Givens[i] : snap.Values[i];
            s.Notes[i] = snap.Notes[i] & layout.AllMask;
        }
        s.ElapsedSeconds = Math.Max(0, snap.ElapsedSeconds);
        s.Errors = Math.Max(0, snap.Errors);
        s.HintsUsed = Math.Max(0, snap.HintsUsed);
        s.Inputs = Math.Max(0, snap.Inputs);
        s.MaxLives = snap.MaxLives;
        s.Lives = snap.Lives;
        s.LivesLost = snap.LivesLost;
        s.CountdownRemaining = snap.CountdownRemaining;
        s.BonusPoints = snap.BonusPoints;
        s.ModeData = snap.ModeData ?? new ModeData();
        s.ModeData.Bombs ??= new List<BombState>();
        return s;
    }

    public GameSnapshot ToSnapshot() => new()
    {
        ModeId = Mode.Id.ToString(),
        Difficulty = Difficulty.ToString(),
        Size = Layout.Size,
        BoxRows = Layout.BoxRows,
        BoxCols = Layout.BoxCols,
        Diagonal = Layout.Diagonal,
        Givens = (int[])Givens.Clone(),
        Solution = (int[])Solution.Clone(),
        Values = (int[])Values.Clone(),
        Notes = (int[])Notes.Clone(),
        ElapsedSeconds = ElapsedSeconds,
        Errors = Errors,
        HintsUsed = HintsUsed,
        Inputs = Inputs,
        Lives = Lives,
        MaxLives = MaxLives,
        LivesLost = LivesLost,
        CountdownRemaining = CountdownRemaining,
        BonusPoints = BonusPoints,
        IsDaily = IsDaily,
        DailyKey = DailyKey,
        IsCustom = IsCustom,
        ModeData = ModeData.Clone(),
        SavedAt = DateTime.Now
    };

    // ------------------------------------------------------------------ requêtes

    public bool IsGiven(int index) => _isGiven[index];
    public bool[] GivenMask => (bool[])_isGiven.Clone();
    public bool IsWrong(int index) => !_isGiven[index] && Values[index] != 0 && Values[index] != Solution[index];
    public int EmptyCount => Values.Count(v => v == 0);
    public int ToFillCount => _isGiven.Count(g => !g);

    public int ProgressPercent
    {
        get
        {
            int total = ToFillCount;
            if (total == 0) return 100;
            int done = 0;
            for (int i = 0; i < Values.Length; i++)
                if (!_isGiven[i] && Values[i] != 0) done++;
            return (int)Math.Round(done * 100.0 / total);
        }
    }

    public int CountPlaced(int digit) => Values.Count(v => v == digit);

    /// <summary>Un chiffre est « terminé » quand il est placé partout (correctement si les erreurs sont visibles).</summary>
    public bool IsDigitComplete(int digit)
    {
        int count = 0;
        for (int i = 0; i < Values.Length; i++)
            if (Values[i] == digit && (!EffectiveShowErrors || Solution[i] == digit)) count++;
        return count >= Layout.Size;
    }

    public HashSet<int> ComputeConflicts()
    {
        var result = new HashSet<int>();
        foreach (var unit in Layout.Units)
        {
            for (int a = 0; a < unit.Length; a++)
            {
                int va = Values[unit[a]];
                if (va == 0) continue;
                for (int b = a + 1; b < unit.Length; b++)
                {
                    if (Values[unit[b]] == va)
                    {
                        result.Add(unit[a]);
                        result.Add(unit[b]);
                    }
                }
            }
        }
        return result;
    }

    public int CurrentScore => ScoreCalculator.Compute(this);
    public int CurrentStars => ScoreCalculator.Stars(this);

    // ------------------------------------------------------------------ actions joueur

    public void Select(int index)
    {
        if (index < 0 || index >= Layout.CellCount) return;
        Selected = index;
        FlashCells = Array.Empty<int>();
        RaiseChanged();
    }

    public void ClearSelection()
    {
        Selected = null;
        RaiseChanged();
    }

    public void MoveSelection(int dRow, int dCol)
    {
        int idx = Selected ?? 0;
        int r = (Layout.Row(idx) + dRow + Layout.Size) % Layout.Size;
        int c = (Layout.Col(idx) + dCol + Layout.Size) % Layout.Size;
        Select(Layout.Index(r, c));
    }

    /// <summary>Saisie d'un chiffre depuis le pavé (valeur ou note selon le mode crayon).</summary>
    public void EnterDigit(int digit)
    {
        if (!CanEdit(out int index)) return;
        if (digit < 1 || digit > Layout.Size) return;

        if (NotesMode) ToggleNote(index, digit);
        else PlaceValue(index, digit, fromHint: false);
    }

    public void EraseSelected()
    {
        if (!CanEdit(out int index)) return;
        if (Values[index] == 0 && Notes[index] == 0) return;
        var move = new Move();
        Record(move, index, 0, 0);
        Commit(move);
        ActiveHint = null;
        RaiseFeedback(FeedbackKind.Erase, index);
        RaiseChanged();
    }

    private bool CanEdit(out int index)
    {
        index = -1;
        if (!IsPlaying) return false;
        if (Mode.IsInputLocked(this))
        {
            RaiseMessage(Mode.StatusText(this) ?? "Saisie verrouillée pour le moment.", MessageKind.Warning);
            return false;
        }
        if (Selected is not int sel)
        {
            RaiseMessage("Touche d'abord une case de la grille.", MessageKind.Info);
            return false;
        }
        if (_isGiven[sel])
        {
            RaiseMessage("Cette case fait partie de la grille de départ.", MessageKind.Info);
            return false;
        }
        index = sel;
        return true;
    }

    private void PlaceValue(int index, int digit, bool fromHint)
    {
        if (Values[index] == digit && !fromHint)
        {
            // Toucher le même chiffre l'efface (comportement habituel des applis de sudoku)
            var clear = new Move();
            Record(clear, index, 0, 0);
            Commit(clear);
            RaiseFeedback(FeedbackKind.Erase, index);
            RaiseChanged();
            return;
        }

        var move = new Move();
        Record(move, index, digit, 0);
        if (Options.AutoRemoveNotes)
        {
            int bit = 1 << digit;
            foreach (var p in Layout.Peers[index])
                if ((Notes[p] & bit) != 0) Record(move, p, Values[p], Notes[p] & ~bit);
        }
        Commit(move);

        Inputs++;
        LastPlacedIndex = index;
        if (!fromHint) ActiveHint = null;

        bool correct = digit == Solution[index];
        if (!EffectiveShowErrors)
        {
            RaiseFeedback(FeedbackKind.Correct, index);
            if (correct) Mode.OnCorrectEntry(this, index);
        }
        else if (correct)
        {
            ModeData.CorrectStreak++;
            RaiseFeedback(FeedbackKind.Correct, index);
            Mode.OnCorrectEntry(this, index);
            if (Options.AutoAdvance && !fromHint) AdvanceSelection(index);
        }
        else
        {
            ModeData.CorrectStreak = 0;
            if (Mode.CountErrors) Errors++;
            RaiseFeedback(FeedbackKind.Wrong, index);
            Mode.OnWrongEntry(this, index);
        }

        CheckCompletion();
        RaiseChanged();
    }

    private void ToggleNote(int index, int digit)
    {
        if (Values[index] != 0)
        {
            RaiseMessage("Efface d'abord le chiffre pour prendre des notes.", MessageKind.Info);
            return;
        }
        var move = new Move();
        Record(move, index, 0, Notes[index] ^ (1 << digit));
        Commit(move);
        RaiseFeedback(FeedbackKind.Note, index);
        RaiseChanged();
    }

    private void AdvanceSelection(int from)
    {
        for (int k = 1; k < Layout.CellCount; k++)
        {
            int i = (from + k) % Layout.CellCount;
            if (!_isGiven[i] && Values[i] == 0) { Selected = i; return; }
        }
    }

    public bool Undo()
    {
        if (!CanUndo) return false;
        var move = _undo.Pop();
        for (int k = move.Changes.Count - 1; k >= 0; k--)
        {
            var ch = move.Changes[k];
            Values[ch.Index] = ch.OldValue;
            Notes[ch.Index] = ch.OldNotes;
        }
        _redo.Push(move);
        if (move.Changes.Count > 0) Selected = move.Changes[0].Index;
        ActiveHint = null;
        RaiseChanged();
        return true;
    }

    public bool Redo()
    {
        if (!CanRedo) return false;
        var move = _redo.Pop();
        foreach (var ch in move.Changes)
        {
            Values[ch.Index] = ch.NewValue;
            Notes[ch.Index] = ch.NewNotes;
        }
        _undo.Push(move);
        if (move.Changes.Count > 0) Selected = move.Changes[0].Index;
        CheckCompletion();
        RaiseChanged();
        return true;
    }

    public void FillAutoNotes()
    {
        if (!IsPlaying) return;
        if (!Mode.AllowAutoNotes)
        {
            RaiseMessage("Les notes automatiques sont désactivées dans ce mode.", MessageKind.Warning);
            return;
        }
        var move = new Move();
        for (int i = 0; i < Values.Length; i++)
        {
            if (_isGiven[i] || Values[i] != 0) continue;
            int cand = SudokuSolver.Candidates(Layout, Values, i);
            if (cand != Notes[i]) Record(move, i, 0, cand);
        }
        if (move.Changes.Count == 0)
        {
            RaiseMessage("Les notes sont déjà à jour.", MessageKind.Info);
            return;
        }
        Commit(move);
        RaiseMessage("✨ Notes remplies automatiquement.", MessageKind.Success);
        RaiseChanged();
    }

    public HintResult? RequestHint()
    {
        if (!IsPlaying) return null;
        if (Mode.TryHandleHint(this)) { RaiseChanged(); return null; }
        if (!Mode.AllowHints)
        {
            RaiseMessage("Aucun indice dans ce mode : à toi de jouer !", MessageKind.Warning);
            return null;
        }

        var hint = HintEngine.FindHint(Layout, Values, Solution, _isGiven, Selected);
        if (hint == null) return null;

        HintsUsed++;
        Selected = hint.Index;
        if (hint.Kind == HintKind.WrongValue)
        {
            var move = new Move();
            Record(move, hint.Index, 0, 0);
            Commit(move);
        }
        else
        {
            PlaceValue(hint.Index, hint.Digit, fromHint: true);
        }
        ActiveHint = hint;
        RaiseFeedback(FeedbackKind.Hint, hint.Index);
        RaiseMessage($"{hint.Title} — {hint.Explanation}", MessageKind.Hint);
        RaiseChanged();
        return hint;
    }

    public CheckOutcome CheckGrid()
    {
        if (!IsPlaying) return new CheckOutcome();
        var outcome = Mode.Check(this);
        FlashCells = outcome.RevealPositions ? outcome.WrongCells : Array.Empty<int>();
        if (!string.IsNullOrEmpty(outcome.Message))
            RaiseMessage(outcome.Message, outcome.WrongCells.Length > 0 ? MessageKind.Warning : MessageKind.Success);
        RaiseChanged();
        return outcome;
    }

    /// <summary>Vérification standard : montre les cases fausses.</summary>
    public CheckOutcome DefaultCheck()
    {
        var wrong = Enumerable.Range(0, Values.Length).Where(IsWrong).ToArray();
        int empty = EmptyCount;
        if (wrong.Length > 0 && !EffectiveShowErrors) HintsUsed++;
        string message = wrong.Length == 0
            ? (empty == 0 ? "Tout est juste !" : $"Aucune erreur pour l'instant · {empty} case(s) à remplir.")
            : $"{wrong.Length} erreur(s) détectée(s), elles clignotent en rouge.";
        return new CheckOutcome { WrongCells = wrong, RevealPositions = true, Message = message };
    }

    public void RevealSolution()
    {
        if (Status != GameStatus.Playing) return;
        Values = (int[])Solution.Clone();
        Notes = new int[Layout.CellCount];
        Status = GameStatus.Revealed;
        RaiseMessage("Solution révélée. La partie est comptée comme abandonnée.", MessageKind.Warning);
        Ended?.Invoke(Status);
        RaiseChanged();
    }

    public void Restart()
    {
        Values = (int[])Givens.Clone();
        Notes = new int[Layout.CellCount];
        _undo.Clear();
        _redo.Clear();
        ElapsedSeconds = 0;
        Errors = 0;
        HintsUsed = 0;
        Inputs = 0;
        LivesLost = 0;
        Lives = MaxLives;
        CountdownRemaining = -1;
        BonusPoints = 0;
        ModeData = new ModeData();
        Status = GameStatus.Playing;
        IsPaused = false;
        LossReason = null;
        ActiveHint = null;
        FlashCells = Array.Empty<int>();
        Selected = null;
        _fullButWrongWarned = false;
        Mode.OnStart(this);
        RaiseMessage("Nouvelle tentative, bonne chance !", MessageKind.Info);
        RaiseChanged();
    }

    public void Tick()
    {
        if (!IsPlaying) return;
        ElapsedSeconds++;
        Mode.OnTick(this);
        RaiseChanged();
    }

    public void Pause()
    {
        if (Status != GameStatus.Playing || IsPaused) return;
        IsPaused = true;
        RaiseChanged();
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        RaiseChanged();
    }

    // ------------------------------------------------------------------ API pour les modes

    public void Win()
    {
        if (Status != GameStatus.Playing) return;
        Status = GameStatus.Won;
        Selected = null;
        RaiseFeedback(FeedbackKind.Win, -1);
        Ended?.Invoke(Status);
        RaiseChanged();
    }

    public void Lose(string reason)
    {
        if (Status != GameStatus.Playing) return;
        Status = GameStatus.Lost;
        LossReason = reason;
        RaiseFeedback(FeedbackKind.Lose, -1);
        RaiseMessage(reason, MessageKind.Danger);
        Ended?.Invoke(Status);
        RaiseChanged();
    }

    public void LoseLife(string reason)
    {
        if (MaxLives <= 0 || Status != GameStatus.Playing) return;
        Lives = Math.Max(0, Lives - 1);
        LivesLost++;
        if (Lives == 0) Lose($"{reason} Plus aucune vie…");
        else RaiseMessage($"{reason} Il te reste {Lives} vie{(Lives > 1 ? "s" : "")}.", MessageKind.Danger);
    }

    /// <summary>Vide des cases du joueur (ex. explosion). L'historique est effacé pour rester cohérent.</summary>
    public int ClearPlayerCells(IEnumerable<int> indices)
    {
        int cleared = 0;
        foreach (var i in indices)
        {
            if (_isGiven[i]) continue;
            if (Values[i] != 0 || Notes[i] != 0) cleared++;
            Values[i] = 0;
            Notes[i] = 0;
        }
        _undo.Clear();
        _redo.Clear();
        return cleared;
    }

    public void RaiseMessage(string text, MessageKind kind)
    {
        LastMessage = new GameMessage(text, kind);
        MessageRaised?.Invoke(LastMessage);
    }

    public void RaiseFeedback(FeedbackKind kind, int index) => Feedback?.Invoke(new GameFeedback(kind, index));

    public void ValidateCompletion()
    {
        if (Status != GameStatus.Playing) return;
        if (Values.SequenceEqual(Solution)) Win();
    }

    public GameResult BuildResult() => new()
    {
        ModeId = Mode.Id.ToString(),
        Difficulty = Difficulty,
        BoardSize = Layout.Size,
        Status = Status,
        TimeSeconds = ElapsedSeconds,
        Errors = Errors,
        Hints = HintsUsed,
        Score = Status == GameStatus.Won ? CurrentScore : 0,
        Stars = CurrentStars,
        LivesLost = LivesLost,
        PeeksUsed = ModeData.PeeksUsed,
        ValidationsUsed = ModeData.ValidationsUsed,
        BombsDefused = ModeData.BombsDefused,
        IsDaily = IsDaily,
        DailyKey = DailyKey,
        LossReason = LossReason
    };

    // ------------------------------------------------------------------ interne

    private void Record(Move move, int index, int newValue, int newNotes)
    {
        move.Changes.Add(new CellChange(index, Values[index], Notes[index], newValue, newNotes));
        Values[index] = newValue;
        Notes[index] = newNotes;
    }

    private void Commit(Move move)
    {
        if (move.Changes.Count == 0) return;
        _undo.Push(move);
        _redo.Clear();
        if (_undo.Count > 500)
        {
            // borne la mémoire : on garde les 400 coups les plus récents
            var keep = _undo.Take(400).Reverse().ToList();
            _undo.Clear();
            foreach (var m in keep) _undo.Push(m);
        }
    }

    private void CheckCompletion()
    {
        if (Status != GameStatus.Playing) return;
        if (Values.Any(v => v == 0)) { _fullButWrongWarned = false; return; }

        if (!Mode.AutoWinOnComplete)
        {
            if (!_fullButWrongWarned)
            {
                _fullButWrongWarned = true;
                RaiseMessage($"Grille remplie ! Appuie sur « {Mode.HintLabel(this)} » pour vérifier.", MessageKind.Info);
            }
            return;
        }

        if (Values.SequenceEqual(Solution)) Win();
        else if (!_fullButWrongWarned)
        {
            _fullButWrongWarned = true;
            RaiseMessage("La grille est remplie mais contient des erreurs.", MessageKind.Warning);
        }
    }

    private void RaiseChanged() => Changed?.Invoke();
}
