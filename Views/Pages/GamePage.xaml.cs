using SudokuPouet.Core.Engine;
using SudokuPouet.Core.Game;
using SudokuPouet.Core.Models;
using SudokuPouet.Core.Modes;
using SudokuPouet.Services;
using SudokuPouet.Views.Controls;

namespace SudokuPouet.Views.Pages;

/// <summary>
/// Écran de jeu. La page ne contient AUCUNE règle de sudoku : elle affiche la <see cref="GameSession"/>,
/// lui transmet les actions du joueur et réagit à ses événements (changement, message, effet, fin).
/// </summary>
public partial class GamePage : ContentPage
{
    private sealed class ToolButton
    {
        public required Border Box { get; init; }
        public required Label Icon { get; init; }
        public required Label Caption { get; init; }
    }

    private sealed class PadKey
    {
        public required int Digit { get; init; }
        public required Border Box { get; init; }
        public required Label DigitLabel { get; init; }
        public required Label Count { get; init; }
    }

    private readonly IGameRepository _repo = ServiceHelper.Get<IGameRepository>();
    private readonly IStatsService _stats = ServiceHelper.Get<IStatsService>();
    private readonly IAchievementService _achievements = ServiceHelper.Get<IAchievementService>();
    private readonly ISettingsService _settings = ServiceHelper.Get<ISettingsService>();
    private readonly IThemeService _theme = ServiceHelper.Get<IThemeService>();
    private readonly IFeedbackService _feedback = ServiceHelper.Get<IFeedbackService>();

    private readonly ConfettiDrawable _confetti = new();
    private readonly List<PadKey> _pad = new();
    private readonly (Label Value, Label Caption)[] _statCells = new (Label, Label)[4];

    private GameLaunchRequest _request;
    private GameSession? _session;
    private IDispatcherTimer? _tickTimer;
    private IDispatcherTimer? _animTimer;
    private CancellationTokenSource? _loadCts;
    private DateTime _transientUntil = DateTime.MinValue;
    private bool _started, _ending, _saveDirty;
    private int _ticksSinceSave;
    private int _statColumns = -1;

    private ToolButton _undoBtn = null!, _redoBtn = null!, _eraseBtn = null!, _notesBtn = null!, _hintBtn = null!, _moreBtn = null!;

    private ThemePalette P => _theme.Current;

    public GamePage(GameLaunchRequest request)
    {
        InitializeComponent();
        _request = request;

        Board.Board.Palette = P;
        Board.CellTouched += OnCellTouched;
        ConfettiView.Drawable = _confetti;
        BoardHost.SizeChanged += (_, _) => LayoutBoard();
        SizeChanged += (_, _) => LayoutPad();

        BuildStatCells();
        BuildTools();
    }

    // =====================================================================  cycle de vie

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _theme.ThemeChanged += OnThemeChanged;
        _settings.Changed += OnSettingsChanged;
        AppEvents.Sleeping += OnAppSleeping;
        ApplyVisualSettings();
        SetKeepScreenOn(_settings.KeepScreenOn);
        StartTimers();

        if (!_started)
        {
            _started = true;
            await LoadAsync(_request);
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _theme.ThemeChanged -= OnThemeChanged;
        _settings.Changed -= OnSettingsChanged;
        AppEvents.Sleeping -= OnAppSleeping;
        StopTimers();
        SetKeepScreenOn(false);
        SaveNow();
    }

    protected override bool OnBackButtonPressed()
    {
        Dispatcher.Dispatch(async () => await ConfirmLeaveAsync());
        return true; // on gère nous-mêmes le retour
    }

    private async Task LoadAsync(GameLaunchRequest request)
    {
        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        var ct = _loadCts.Token;

        LoadingOverlay.Opacity = 1;
        LoadingOverlay.IsVisible = true;
        LoadingLabel.Text = request.Resume != null ? "Reprise de ta partie…" : "Génération d'une grille à solution unique…";

        GameSession session;
        try
        {
            session = await Task.Run(() => GameFactory.Create(request, ct), ct);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "Création de la partie");
            if (request.Resume != null)
                ErrorHandler.FireAndForget(() => _repo.DeleteAsync(), "Suppression d'une sauvegarde invalide");
            await DisplayAlert("Impossible de lancer la partie",
                (request.Resume != null
                    ? "La sauvegarde est illisible : elle a été supprimée."
                    : "La grille n'a pas pu être générée.") + $"\n\nDétail : {ex.Message}", "OK");
            await Navigation.PopToRootAsync();
            return;
        }

        _request = request;
        Attach(session);
        try { await LoadingOverlay.FadeTo(0, 220, Easing.CubicOut); } catch { /* ignoré */ }
        LoadingOverlay.IsVisible = false;
        await ShowModeIntroIfNeededAsync(session);
    }

    private void Attach(GameSession s)
    {
        Detach();
        _session = s;
        _ending = false;

        s.Options = new SessionOptions
        {
            ShowErrors = _settings.ShowErrors,
            AutoRemoveNotes = _settings.AutoRemoveNotes,
            AutoAdvance = _settings.AutoAdvance
        };
        s.Changed += OnSessionChanged;
        s.MessageRaised += OnSessionMessage;
        s.Feedback += OnSessionFeedback;
        s.Ended += OnSessionEnded;

        Board.Board.Session = s;
        Board.Board.ResetEffects();

        ModeTitle.Text = $"{s.Mode.Icon} {s.Mode.Name}";
        var subtitle = $"{s.Difficulty.DisplayName()} · {s.Layout.Size}×{s.Layout.Size}";
        if (s.IsCustom) subtitle = "Grille importée · " + subtitle;
        if (s.IsDaily) subtitle += $" · {s.DailyKey}";
        ModeSubtitle.Text = subtitle;

        ResultOverlay.IsVisible = false;
        PauseOverlay.IsVisible = false;
        _confetti.Stop();
        ConfettiView.IsVisible = false;

        BuildPad(s);
        LayoutPad();
        LayoutBoard();
        _statColumns = -1;
        _transientUntil = DateTime.MinValue;
        RefreshAll();

        ShowBanner(new GameMessage(s.Mode.StatusText(s) ?? $"{s.Mode.Icon} {s.Mode.Tagline}", MessageKind.Info), 3000);
        _saveDirty = true;
        SaveNow();
    }

    private void Detach()
    {
        if (_session == null) return;
        _session.Changed -= OnSessionChanged;
        _session.MessageRaised -= OnSessionMessage;
        _session.Feedback -= OnSessionFeedback;
        _session.Ended -= OnSessionEnded;
        _session = null;
    }

    private async Task ShowModeIntroIfNeededAsync(GameSession s)
    {
        if (s.Mode.Id == GameModeId.Classique) return;
        string key = $"intro_seen_{s.Mode.Id}";
        if (Preferences.Default.Get(key, false)) return;
        Preferences.Default.Set(key, true);

        s.Pause();
        await DisplayAlert($"{s.Mode.Icon} {s.Mode.Name}", s.Mode.Description, "Compris !");
        s.Resume();
    }

    // =====================================================================  timers

    private void StartTimers()
    {
        _tickTimer ??= CreateTimer(TimeSpan.FromSeconds(1), OnTick);
        _animTimer ??= CreateTimer(TimeSpan.FromMilliseconds(33), OnAnimationFrame);
        _tickTimer.Start();
        _animTimer.Start();
    }

    private void StopTimers()
    {
        _tickTimer?.Stop();
        _animTimer?.Stop();
    }

    private IDispatcherTimer CreateTimer(TimeSpan interval, Action action)
    {
        var timer = Dispatcher.CreateTimer();
        timer.Interval = interval;
        timer.IsRepeating = true;
        timer.Tick += (_, _) =>
        {
            try { action(); }
            catch (Exception ex) { AppLog.Error(ex, "Minuterie de jeu"); }
        };
        return timer;
    }

    private void OnTick()
    {
        _session?.Tick();
        _ticksSinceSave++;
        if (_saveDirty && _ticksSinceSave >= 3) SaveNow();
    }

    private void OnAnimationFrame()
    {
        if (Board.Board.IsAnimating) Board.Invalidate();
        if (_confetti.IsRunning) ConfettiView.Invalidate();
        else if (ConfettiView.IsVisible)
        {
            ConfettiView.IsVisible = false;
            _confetti.Stop();
        }
    }

    // =====================================================================  sauvegarde

    private void SaveNow()
    {
        var s = _session;
        if (s == null || s.Status != GameStatus.Playing) return;
        var snapshot = s.ToSnapshot(); // copie complète prise sur le thread UI
        _saveDirty = false;
        _ticksSinceSave = 0;
        ErrorHandler.FireAndForget(() => _repo.SaveAsync(snapshot), "Sauvegarde automatique");
    }

    private void OnAppSleeping()
    {
        var s = _session;
        if (s == null || s.Status != GameStatus.Playing) return;
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (!s.IsPaused) ShowPause();
            SaveNow();
        });
    }

    // =====================================================================  construction de l'UI

    private void BuildStatCells()
    {
        for (int k = 0; k < 4; k++)
        {
            var value = Ui.Text("", 18, true, align: TextAlignment.Center);
            value.LineBreakMode = LineBreakMode.NoWrap;
            var caption = Ui.Text("", 11, colorKey: "TextMutedColor", align: TextAlignment.Center);
            caption.LineBreakMode = LineBreakMode.NoWrap;
            var stack = new VerticalStackLayout { Spacing = 0, Children = { value, caption } };
            StatsGrid.Add(stack, k, 0);
            _statCells[k] = (value, caption);
        }
    }

    private void BuildTools()
    {
        _undoBtn = AddTool(0, "↶", "Annuler", () => _session?.Undo());
        _redoBtn = AddTool(1, "↷", "Rétablir", () => _session?.Redo());
        _eraseBtn = AddTool(2, "⌫", "Effacer", () => _session?.EraseSelected());
        _notesBtn = AddTool(3, "✏️", "Notes", ToggleNotes);
        _hintBtn = AddTool(4, "💡", "Indice", () => _session?.RequestHint());
        _moreBtn = AddTool(5, "⋯", "Plus", () => Dispatcher.Dispatch(async () =>
            await ErrorHandler.RunAsync(this, ShowMoreMenuAsync, "Le menu n'a pas pu s'ouvrir.", "Jeu.Menu")));
    }

    private ToolButton AddTool(int column, string icon, string caption, Action action)
    {
        var iconLabel = Ui.Text(icon, 20, align: TextAlignment.Center);
        var captionLabel = Ui.Text(caption, 11, true, "TextMutedColor", TextAlignment.Center);
        captionLabel.LineBreakMode = LineBreakMode.TailTruncation;
        var box = new Border
        {
            Padding = new Thickness(2, 8),
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
            Content = new VerticalStackLayout { Spacing = 2, Children = { iconLabel, captionLabel } }
        };
        box.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceColor");
        box.SetDynamicResource(Border.StrokeProperty, "BorderColor");
        AddInstantTap(box, action);
        ToolsGrid.Add(box, column, 0);
        return new ToolButton { Box = box, Icon = iconLabel, Caption = captionLabel };
    }

    private void BuildPad(GameSession s)
    {
        PadGrid.Children.Clear();
        PadGrid.ColumnDefinitions.Clear();
        _pad.Clear();
        int n = s.Layout.Size;

        for (int d = 1; d <= n; d++)
        {
            PadGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var digit = new Label
            {
                Text = d.ToString(),
                FontFamily = "OpenSansSemibold",
                FontSize = 26,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
            var count = new Label
            {
                FontSize = 10,
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.End,
                Margin = new Thickness(0, 0, 6, 4)
            };
            count.SetDynamicResource(Label.TextColorProperty, "TextMutedColor");
            var box = new Border
            {
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
                HeightRequest = 64,
                Content = new Grid { Children = { digit, count } },
                Shadow = new Shadow { Brush = new SolidColorBrush(Colors.Black), Opacity = 0.05f, Radius = 8, Offset = new Point(0, 3) }
            };
            box.SetDynamicResource(Border.StrokeProperty, "BorderColor");
            int value = d;
            AddInstantTap(box, () => _session?.EnterDigit(value));
            PadGrid.Add(box, d - 1, 0);
            _pad.Add(new PadKey { Digit = d, Box = box, DigitLabel = digit, Count = count });
        }
    }

    /// <summary>Tap à réponse immédiate (l'action d'abord, l'animation ensuite).</summary>
    private void AddInstantTap(View view, Action action)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            try { action(); }
            catch (Exception ex) { AppLog.Error(ex, "Action de jeu"); }
            _ = BounceAsync(view);
        };
        view.GestureRecognizers.Add(tap);
    }

    private static async Task BounceAsync(View view)
    {
        try
        {
            await view.ScaleTo(0.9, 50, Easing.CubicOut);
            await view.ScaleTo(1, 90, Easing.CubicOut);
        }
        catch { /* ignoré */ }
    }

    private void LayoutBoard()
    {
        double side = Math.Min(BoardHost.Width, BoardHost.Height);
        if (side <= 0) return;
        side = Math.Min(side, 600);
        Board.WidthRequest = side;
        Board.HeightRequest = side;
    }

    private void LayoutPad()
    {
        if (_pad.Count == 0 || Width <= 0) return;
        double available = Math.Min(Width, 640) - 28;
        int n = _pad.Count;
        double keyWidth = (available - 6 * (n - 1)) / n;
        double keyHeight = Math.Clamp(keyWidth * 1.3, 52, 76);
        double font = Math.Clamp(keyWidth * 0.55, 20, 34);
        foreach (var key in _pad)
        {
            key.Box.HeightRequest = keyHeight;
            key.DigitLabel.FontSize = _session?.NotesMode == true ? font * 0.7 : font;
        }
    }

    // =====================================================================  rafraîchissement

    private void OnSessionChanged()
    {
        _saveDirty = true;
        RefreshAll();
    }

    private void RefreshAll()
    {
        var s = _session;
        if (s == null) return;
        UpdateStats(s);
        UpdateTools(s);
        UpdatePad(s);
        UpdateStatusBanner(s);
        Board.Board.Hidden = s.IsPaused;
        Board.Invalidate();
    }

    private void UpdateStats(GameSession s)
    {
        var cells = new List<(string Value, string Caption, Color? Color)>();

        if (s.CountdownRemaining >= 0)
            cells.Add((Ui.FormatTime(s.CountdownRemaining), "Restant", s.CountdownRemaining <= 30 ? P.Danger : P.Warning));
        else if (!s.Mode.ShowTimer)
            cells.Add(("∞", "Zen", null));
        else if (_settings.ShowTimer)
            cells.Add((Ui.FormatTime(s.ElapsedSeconds), "Temps", null));
        else
            cells.Add(("••:••", "Temps", null));

        if (s.MaxLives > 0)
            cells.Add((Hearts(s), "Vies", s.Lives <= 1 ? P.Danger : P.Danger.WithAlpha(0.85f)));
        if (s.Mode.Id == GameModeId.Explosif)
            cells.Add(($"✂ {s.ModeData.BombsDefused}", "Désamorcées", P.Success));
        if (s.Mode.Id == GameModeId.Enigme)
            cells.Add(($"{s.ModeData.ValidationsLeft}", "Validations", null));
        if (s.Mode.Id == GameModeId.Invisible)
            cells.Add(($"{s.ModeData.PeeksLeft}", "Coups d'œil", null));
        if (s.Mode.CountErrors && s.MaxLives == 0)
            cells.Add(($"{s.Errors}", "Erreurs", s.Errors > 0 ? P.Danger : null));
        if (s.Mode.HasScore)
            cells.Add(($"{s.CurrentScore:N0}", "Score", P.Primary));
        cells.Add(($"{s.ProgressPercent} %", "Progression", null));
        if (!s.Mode.HasScore)
            cells.Add(($"{s.HintsUsed}", "Indices", null));

        int count = Math.Min(4, cells.Count);
        if (count != _statColumns)
        {
            _statColumns = count;
            StatsGrid.ColumnDefinitions.Clear();
            for (int k = 0; k < count; k++) StatsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            for (int k = 0; k < 4; k++)
                ((View)_statCells[k].Value.Parent).IsVisible = k < count;
        }

        for (int k = 0; k < count; k++)
        {
            var (value, caption) = _statCells[k];
            value.Text = cells[k].Value;
            caption.Text = cells[k].Caption;
            value.TextColor = cells[k].Color ?? P.Text;
        }
    }

    private static string Hearts(GameSession s) =>
        s.MaxLives > 5
            ? $"❤ {s.Lives}"
            : new string('❤', Math.Max(0, s.Lives)) + new string('♡', Math.Max(0, s.MaxLives - s.Lives));

    private void UpdateTools(GameSession s)
    {
        bool playing = s.Status == GameStatus.Playing;
        _undoBtn.Box.Opacity = s.CanUndo ? 1 : 0.4;
        _redoBtn.Box.Opacity = s.CanRedo ? 1 : 0.4;

        bool canErase = playing && s.Selected is int sel && !s.IsGiven(sel) && (s.Values[sel] != 0 || s.Notes[sel] != 0);
        _eraseBtn.Box.Opacity = canErase ? 1 : 0.4;

        _notesBtn.Box.BackgroundColor = s.NotesMode ? P.Primary : P.Surface;
        _notesBtn.Caption.TextColor = s.NotesMode ? P.OnPrimary : P.TextMuted;
        _notesBtn.Icon.TextColor = s.NotesMode ? P.OnPrimary : P.Text;
        _notesBtn.Caption.Text = s.NotesMode ? "Notes ON" : "Notes";

        _hintBtn.Icon.Text = s.Mode.HintIcon(s);
        _hintBtn.Caption.Text = s.Mode.HintLabel(s);
        bool hintUseful = playing && (s.Mode.AllowHints || s.Mode.Id is GameModeId.Enigme or GameModeId.Invisible);
        _hintBtn.Box.Opacity = hintUseful ? 1 : 0.4;
        _moreBtn.Box.Opacity = playing ? 1 : 0.4;
    }

    private void UpdatePad(GameSession s)
    {
        bool kids = s.Mode.IsKids;
        foreach (var key in _pad)
        {
            int remaining = s.Layout.Size - s.CountPlaced(key.Digit);
            bool complete = s.IsDigitComplete(key.Digit);
            key.Count.Text = remaining > 0 ? remaining.ToString() : "✓";
            key.Box.Opacity = complete && _settings.HideCompletedDigits ? 0.35 : 1;
            key.Box.BackgroundColor = s.NotesMode ? P.PrimarySoft : P.Surface;
            key.DigitLabel.TextColor = kids
                ? P.KidsDigits[(key.Digit - 1) % P.KidsDigits.Length]
                : s.NotesMode ? P.TextMuted : P.Primary;
        }
    }

    // =====================================================================  bandeau de messages

    private void OnSessionMessage(GameMessage message) =>
        ShowBanner(message, message.Kind == MessageKind.Hint ? 6500 : 3200);

    private void ShowBanner(GameMessage message, int durationMs)
    {
        _transientUntil = DateTime.Now.AddMilliseconds(durationMs);
        ApplyBanner(message.Text, message.Kind);
        if (!Banner.IsVisible)
        {
            Banner.Opacity = 0;
            Banner.IsVisible = true;
            _ = Banner.FadeTo(1, 160);
        }
    }

    private void UpdateStatusBanner(GameSession s)
    {
        if (DateTime.Now < _transientUntil) return;
        var status = s.Status == GameStatus.Playing ? s.Mode.StatusText(s) : null;
        if (status != null)
        {
            ApplyBanner(status, MessageKind.Info);
            Banner.Opacity = 1;
            Banner.IsVisible = true;
        }
        else if (Banner.IsVisible)
        {
            Banner.IsVisible = false;
        }
    }

    private void ApplyBanner(string text, MessageKind kind)
    {
        var color = kind switch
        {
            MessageKind.Success => P.Success,
            MessageKind.Warning => P.Warning,
            MessageKind.Danger => P.Danger,
            MessageKind.Hint => P.Accent,
            _ => P.Primary
        };
        Banner.BackgroundColor = color.WithAlpha(P.IsDark ? 0.22f : 0.14f);
        BannerLabel.TextColor = P.Text;
        BannerLabel.Text = text;
    }

    // =====================================================================  actions joueur

    private void OnCellTouched(int index)
    {
        var s = _session;
        if (s == null || !s.IsPlaying) return;
        s.Select(index);
    }

    private void ToggleNotes()
    {
        var s = _session;
        if (s == null || !s.IsPlaying) return;
        s.NotesMode = !s.NotesMode;
        LayoutPad();
        RefreshAll();
        ShowBanner(new GameMessage(s.NotesMode
            ? "✏️ Mode notes : les chiffres s'écrivent en petit comme candidats."
            : "✏️ Mode notes désactivé.", MessageKind.Info), 2200);
        _feedback.Tap();
    }

    private void OnSessionFeedback(GameFeedback f)
    {
        var fx = Board.Board;
        switch (f.Kind)
        {
            case FeedbackKind.Correct:
                fx.Flash(f.Index, FxKind.Pop);
                _feedback.Tap();
                break;
            case FeedbackKind.Wrong:
                fx.Flash(f.Index, FxKind.Error);
                _feedback.Error();
                _ = ShakeAsync(6);
                break;
            case FeedbackKind.Hint:
                fx.Flash(f.Index, FxKind.Hint);
                break;
            case FeedbackKind.Note:
                _feedback.Tap();
                break;
            case FeedbackKind.Explosion:
                fx.Flash(f.Index, FxKind.Explosion);
                _feedback.Error();
                _ = ShakeAsync(14);
                break;
            case FeedbackKind.Defused:
                fx.Flash(f.Index, FxKind.Defused);
                _feedback.Success();
                break;
            case FeedbackKind.Win:
                fx.StartWinWave();
                _feedback.Success();
                break;
            case FeedbackKind.Lose:
                _feedback.Error();
                _ = ShakeAsync(10);
                break;
        }
        Board.Invalidate();
    }

    private async Task ShakeAsync(double amplitude)
    {
        try
        {
            await Board.TranslateTo(-amplitude, 0, 40);
            await Board.TranslateTo(amplitude, 0, 40);
            await Board.TranslateTo(-amplitude / 2, 0, 40);
            await Board.TranslateTo(0, 0, 40);
        }
        catch { /* ignoré */ }
    }

    private async void OnBackClicked(object? sender, EventArgs e) => await ConfirmLeaveAsync();

    private async Task ConfirmLeaveAsync()
    {
        var s = _session;
        if (s == null || s.Status != GameStatus.Playing || ResultOverlay.IsVisible)
        {
            await Navigation.PopToRootAsync();
            return;
        }

        bool wasPaused = s.IsPaused;
        s.Pause();
        bool leave = await DisplayAlert("Quitter la partie ?",
            "Ta progression est sauvegardée automatiquement : tu pourras la reprendre depuis l'accueil.",
            "Quitter", "Continuer");
        if (leave)
        {
            SaveNow();
            await Navigation.PopToRootAsync();
        }
        else if (!wasPaused)
        {
            s.Resume();
        }
    }

    private void OnPauseClicked(object? sender, EventArgs e)
    {
        var s = _session;
        if (s == null || s.Status != GameStatus.Playing) return;
        if (s.IsPaused) HidePause();
        else ShowPause();
    }

    private void ShowPause()
    {
        var s = _session;
        if (s == null) return;
        s.Pause();
        PauseDetails.Text = $"{s.Mode.Icon} {s.Mode.Name} · {s.Difficulty.DisplayName()}\n" +
                            $"Temps : {Ui.FormatTime(s.ElapsedSeconds)} · Progression : {s.ProgressPercent} %";
        PauseOverlay.Opacity = 0;
        PauseOverlay.IsVisible = true;
        _ = PauseOverlay.FadeTo(1, 160);
        SaveNow();
    }

    private void HidePause()
    {
        PauseOverlay.IsVisible = false;
        _session?.Resume();
    }

    private void OnResumeClicked(object? sender, EventArgs e) => HidePause();

    private async void OnRestartClicked(object? sender, EventArgs e) => await RestartAsync();

    private async Task RestartAsync()
    {
        var s = _session;
        if (s == null) return;
        bool ok = await DisplayAlert("Recommencer ?", "La grille sera remise à zéro (même grille, chrono et erreurs réinitialisés).", "Recommencer", "Annuler");
        if (!ok) return;
        PauseOverlay.IsVisible = false;
        Board.Board.ResetEffects();
        s.Restart();
        SaveNow();
    }

    private async void OnQuitClicked(object? sender, EventArgs e)
    {
        SaveNow();
        await Navigation.PopToRootAsync();
    }

    private async Task ShowMoreMenuAsync()
    {
        var s = _session;
        if (s == null || s.Status != GameStatus.Playing) return;

        var options = new List<(string Label, Func<Task> Action)>();
        if (s.Mode.AllowAutoNotes)
            options.Add(("✨ Notes automatiques", () => { s.FillAutoNotes(); return Task.CompletedTask; }));
        if (s.Mode.Id != GameModeId.Enigme)
            options.Add(("🔍 Vérifier la grille", () => { s.CheckGrid(); return Task.CompletedTask; }));
        options.Add(("📤 Partager la grille", ShareAsync));
        options.Add(("🎨 Changer de thème", PickThemeAsync));
        options.Add(("📘 Règles du mode", () => DisplayAlert($"{s.Mode.Icon} {s.Mode.Name}", s.Mode.Description, "OK")));
        options.Add(("🔁 Recommencer", RestartAsync));
        if (s.Mode.AllowReveal)
            options.Add(("🏳️ Abandonner (voir la solution)", RevealAsync));

        var choice = await DisplayActionSheet("Options", "Annuler", null, options.Select(o => o.Label).ToArray());
        var selected = options.FirstOrDefault(o => o.Label == choice);
        if (selected.Action != null) await selected.Action();
    }

    private async Task RevealAsync()
    {
        var s = _session;
        if (s == null) return;
        bool ok = await DisplayAlert("Abandonner ?", "La solution sera affichée et la partie comptée comme abandonnée.", "Voir la solution", "Annuler");
        if (ok) s.RevealSolution();
    }

    private async Task ShareAsync()
    {
        var s = _session;
        if (s == null) return;
        string text = $"🧩 Sudoku Pouet — {s.Mode.Name} ({s.Difficulty.DisplayName()})\n\n" +
                      PuzzleParser.ToText(s.Layout, s.Givens) +
                      $"\n\nÀ importer : {PuzzleParser.ToCompact(s.Givens)}";
        try
        {
            await Share.Default.RequestAsync(new ShareTextRequest { Title = "Partager la grille", Text = text });
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "Partage");
            await Clipboard.Default.SetTextAsync(text);
            await DisplayAlert("Copié 📋", "Le partage n'est pas disponible : la grille a été copiée dans le presse-papiers.", "OK");
        }
    }

    private async Task PickThemeAsync()
    {
        var themes = _theme.Themes;
        var labels = new List<string> { "🌗 Auto (système)" };
        labels.AddRange(themes.Select(t => $"{t.Emoji} {t.Name}"));
        var choice = await DisplayActionSheet("Thème", "Annuler", null, labels.ToArray());
        if (choice == null || choice == "Annuler") return;
        string id = choice == labels[0] ? "auto" : themes[labels.IndexOf(choice) - 1].Id;
        _settings.ThemeId = id;
        _theme.Apply(id);
    }

    // =====================================================================  fin de partie

    private void OnSessionEnded(GameStatus status) =>
        Dispatcher.Dispatch(async () => await HandleEndAsync());

    private async Task HandleEndAsync()
    {
        var s = _session;
        if (s == null || _ending) return;
        _ending = true;

        var result = s.BuildResult();
        var unlocked = new List<AchievementDefinition>();
        bool newRecord = false;
        StatsSummary? after = null;

        try
        {
            await _repo.DeleteAsync();
            var before = await _stats.GetSummaryAsync();
            await _stats.RecordAsync(result);
            after = await _stats.GetSummaryAsync();
            unlocked = await _achievements.EvaluateAsync(result, after);
            newRecord = result.Won && s.Layout.Size == 9 && s.Mode.ShowTimer &&
                        (!before.BestTimes.TryGetValue(s.Difficulty, out var previous) || result.TimeSeconds < previous) &&
                        before.Won > 0;
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "Enregistrement de fin de partie");
        }

        await Task.Delay(result.Won ? 1200 : 700);
        ShowResult(s, result, unlocked, newRecord, after);
    }

    private void ShowResult(GameSession s, GameResult result, List<AchievementDefinition> unlocked, bool newRecord, StatsSummary? summary)
    {
        switch (result.Status)
        {
            case GameStatus.Won:
                ResultEmoji.Text = s.Mode.IsKids ? "🦄" : "🎉";
                ResultTitle.Text = s.Mode.IsKids ? "Bravo, champion !" : "Victoire !";
                ResultSubtitle.Text = $"{s.Mode.Icon} {s.Mode.Name} · {s.Difficulty.DisplayName()}";
                break;
            case GameStatus.Lost:
                ResultEmoji.Text = s.Mode.Id switch { GameModeId.Explosif => "💥", GameModeId.Chrono => "⏰", GameModeId.Enigme => "🔒", _ => "💔" };
                ResultTitle.Text = "Perdu…";
                ResultSubtitle.Text = result.LossReason ?? "La prochaine sera la bonne !";
                break;
            default:
                ResultEmoji.Text = "🏳️";
                ResultTitle.Text = "Solution révélée";
                ResultSubtitle.Text = "Prends le temps d'observer la grille, puis retente ta chance.";
                break;
        }
        ResultStars.Text = result.Won ? ScoreCalculator.StarsText(result.Stars) : "";
        ResultStars.IsVisible = result.Won;

        ResultStats.Children.Clear();
        var stats = new List<(string, string)> { (Ui.FormatTime(result.TimeSeconds), "Temps") };
        if (s.Mode.CountErrors) stats.Add((result.Errors.ToString(), "Erreurs"));
        else stats.Add((result.Hints.ToString(), "Indices"));
        stats.Add(s.Mode.HasScore ? (result.Score.ToString("N0"), "Score") : ($"{s.ProgressPercent} %", "Rempli"));
        for (int k = 0; k < stats.Count; k++)
        {
            var box = new VerticalStackLayout
            {
                Spacing = 0,
                Children =
                {
                    Ui.Text(stats[k].Item1, 20, true, align: TextAlignment.Center),
                    Ui.Text(stats[k].Item2, 11, colorKey: "TextMutedColor", align: TextAlignment.Center)
                }
            };
            ResultStats.Add(box, k, 0);
        }

        ResultExtras.Children.Clear();
        if (newRecord) ResultExtras.Children.Add(Ui.Chip($"🏅 Nouveau record de temps en {s.Difficulty.DisplayName()} !", "PrimarySoftColor", "TextColor", 13));
        if (s.IsDaily && result.Won && summary != null)
            ResultExtras.Children.Add(Ui.Chip($"🔥 Série du défi du jour : {summary.CurrentDailyStreak} jour(s)", "PrimarySoftColor", "TextColor", 13));
        foreach (var a in unlocked)
            ResultExtras.Children.Add(Ui.Chip($"🏆 Succès débloqué : {a.Icon} {a.Title}", "PrimarySoftColor", "TextColor", 13));

        ResultOverlay.Opacity = 0;
        ResultOverlay.IsVisible = true;
        ResultCard.Scale = 0.85;
        _ = ResultOverlay.FadeTo(1, 200);
        _ = ResultCard.ScaleTo(1, 380, Easing.SpringOut);

        if (result.Won)
        {
            ConfettiView.IsVisible = true;
            _confetti.Start((float)Math.Max(Width, 300), new[] { P.Primary, P.Accent, P.Success, P.Danger, P.Warning });
        }
    }

    private async void OnPlayAgainClicked(object? sender, EventArgs e)
    {
        var s = _session;
        if (s == null) return;
        ResultOverlay.IsVisible = false;
        await LoadAsync(_request.Replay(s));
    }

    private async void OnHomeClicked(object? sender, EventArgs e) => await Navigation.PopToRootAsync();

    // =====================================================================  thème & réglages

    private void OnThemeChanged()
    {
        Board.Board.Palette = P;
        RefreshAll();
    }

    private void OnSettingsChanged(string key)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ApplyVisualSettings();
            if (_session != null)
            {
                _session.Options.ShowErrors = _settings.ShowErrors;
                _session.Options.AutoRemoveNotes = _settings.AutoRemoveNotes;
                _session.Options.AutoAdvance = _settings.AutoAdvance;
            }
            RefreshAll();
        });
    }

    private void ApplyVisualSettings()
    {
        Board.Board.Palette = P;
        Board.Board.HighlightPeers = _settings.HighlightPeers;
        Board.Board.HighlightSameDigit = _settings.HighlightSameDigit;
    }

    private static void SetKeepScreenOn(bool on)
    {
        try { DeviceDisplay.Current.KeepScreenOn = on; }
        catch (Exception ex) { AppLog.Warn("KeepScreenOn indisponible : " + ex.Message); }
    }
}
